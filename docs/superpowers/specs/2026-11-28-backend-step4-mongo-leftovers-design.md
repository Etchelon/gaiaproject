# Backend modernization, step 4: the last of MongoDB leaves the libraries

Date: 2026-11-28. Branch: `develop/upgrade`. Fourth step of the roadmap in
`2026-11-27-backend-step1-playable-on-local-supabase-design.md`. Not
reviewed by the owner before building, on their instruction of 2026-11-27
("keep going until the end of the whole macro-plan, or until you need me").
The decisions the owner may want to revisit are listed at the end.

## Why

The server project is plain .NET since step 3, but the libraries under it
are not. A saved game is still written by MongoDB's serializer, driven by
about 150 `Bson*` attributes on 79 model files; game ids are MongoDB
ObjectIds; stored classes inherit `MongoEntity`. This was step 1's stopgap
("keep the annotations, store the JSON they produce"). Two more packages
hang on in the Engine for one use each: Newtonsoft (the map loader) and
MoreLinq (one action handler). The owner asked for as few dependencies as
possible and for MongoDB to be gone.

## Goal

No MongoDB, Newtonsoft or MoreLinq package is referenced by any project
under `Backend/Libraries` or by `Backend/Server`. A saved game is plain
JSON written by `System.Text.Json`. Nothing a player or the website can
observe changes: every recorded game still replays, and no stored snapshot
answer changes.

## Non-goals

- No change to the game rules, the views, the routes, the hub, or the
  database schema (`games.state` stays one `jsonb` document; the website
  never reads it, so `db.ts` does not change).
- No change to how the server reaches the database (the Supabase client
  stays; a direct Postgres connection remains the owner's decision).
- Games saved in the old format are not migrated: the local database is
  reset, as agreed at the start ("everything starts fresh"). No hosted
  database exists yet.
- The test projects may keep Newtonsoft for comparing JSON: the goal is
  about what ships.

## Anti-goals

- A snapshot or a recorded answer edited to make a test pass. The only
  thing under `Recordings/` that changes is the two stored documents inside
  each recording's first line, converted by reading them with the old
  serializer and writing them with the new one, and proven equivalent
  before the old serializer is removed.
- A model class reshaped "while we are there". Classes lose their MongoDB
  attributes and base class and gain the few `System.Text.Json` attributes
  the format needs; nothing else.

## Today's format, precisely

What MongoDB.Bson stores for these classes (checked against the code and
the recordings):

- **Members:** properties that have a setter of any visibility, and public
  fields (there is one: `GaiaProjectGame.Actions`). A get-only property is
  never stored, whether or not it carries `[BsonIgnore]`:
  `Building.PowerValueInFederation`, `PlayerState.NavigationRange`, and
  the `Type` and `Description` members of actions, decisions and incomes
  are all computed and absent from documents. Two properties have a
  non-public setter: `PendingDecision.PlayerId` (stored) and
  `Notification.Type` (never stored, see below).
- **Omissions:** 23 members are `[BsonIgnoreIfNull]` and 13 (all `bool`)
  are `[BsonIgnoreIfDefault]`: they are left out of the document when null
  or false. This matters: three of the nullable ones have a non-null
  initialiser (`GaiaProjectGame.Actions`, `GaiaProjectGame.GameLogs`,
  `PlayerInGame.Actions`), and storage sets a game's `Actions` to null when
  the game ends. Because the member is then missing, reading the game back
  gives the initialiser (an empty list), not null, and code such as
  `Clone()` relies on that.
- **Names:** C# names, except the id, written as `"_id": {"$oid": …}`.
- **Polymorphism:** three stored families: player actions (31 classes),
  pending decisions (11) and incomes (3; they also occur inside one decision
  class). The discriminator is a member named `_t`: a string for actions,
  and an array `["Income", "ResourceIncome"]` for incomes and decisions.
  `NullAction` is concrete but not a stored type (its `Type` throws).
  Notifications also carry MongoDB attributes but are stored nowhere: every
  notification method of the data provider is a stub.
- **Values:** enums are numbers; dates are UTC with millisecond precision;
  none of these occur in stored classes: dictionaries, `DateTimeOffset`,
  `TimeSpan`, floating point, `Guid`, structs, tuples, members typed as
  `object` or an interface.
- **Construction:** `Building` has only a private parameterless
  constructor, which MongoDB uses.

## Design

### 1. The new stored format

Written and read by `GameDocumentSerializer`, the one place that knows the
format, now on `System.Text.Json`. It stores **exactly the members stored
today, and omits exactly what is omitted today**:

- Fields are included; a property without a setter is never written,
  whatever its type (the serializer drops them itself: `System.Text.Json`'s
  own option for read-only properties does not cover collection-typed ones
  such as the computed `GaiaProjectGame.PendingDecisions`), which is why
  `[BsonIgnore]` needs no replacement on a get-only member; a settable member that is `[BsonIgnore]`
  today becomes `[JsonIgnore]`; `PendingDecision.PlayerId` keeps being
  stored through its non-public setter (`[JsonInclude]`).
- `[BsonIgnoreIfNull]` becomes "ignore when writing null" and
  `[BsonIgnoreIfDefault]` "ignore when writing default", one for one, so a
  missing member keeps meaning what it means today.
- Names are the C# names. The id is the plain member `Id`.
- The three families declare their subclasses on the base class
  (`[JsonPolymorphic]` and `[JsonDerivedType]`), with a string
  discriminator in a member named `$type` whose value is the class name.
  (`Type` is taken: the families have a computed member of that name.)
  Postgres `jsonb` reorders the keys of an object, so the reader accepts
  the discriminator anywhere in the object
  (`AllowOutOfOrderMetadataProperties`). `NullAction` is not registered.
- Enums are numbers. Dates are written in UTC with millisecond precision
  and read back as UTC from any ISO 8601 form; a date of unspecified kind is
  treated as local time when written, as MongoDB does.
- `Building` is constructed through its private constructor
  (`[JsonConstructor]`).
- Game ids stay 24 lowercase hexadecimal characters (the smoke scripts and
  tests check that shape), generated from random bytes.
- One member stored today is not stored any more: `Hex.Id`, a get-only
  property computed from the hex's sector and index, which MongoDB stores
  because of its name. Reading recomputes it, so nothing is lost; the proof's
  "same members" check has this single, commented exemption.
- `MongoEntity` and `IMongoEntity` go; a stored class simply has its
  `Id`. `MongoEntity`'s `Version` is never read; its `Timestamp` is read
  in one place, the notification view (`Backend/Server/Users/UserViews.cs`),
  which takes `DateCreated` instead (no notification is ever returned, so
  nothing observable changes).
- Notifications lose their MongoDB attributes and get nothing in return:
  they are not part of any stored format. `GameNotes` (a model class
  nothing uses) is deleted.

### 2. Proving the new format loses nothing

While both serializers exist (the new one is added beside the old one
first), three checks, all on the **unconverted** recordings:

1. **Round trip through the new format, compared in the old one.** For
   every stored document there is (the two documents of every recording's
   first line, and the game document after every line of every replay,
   ended games included): read the old text into an object, write that
   object with the new serializer, read it back into a second object, and
   assert that the **old** serializer writes both objects to the same text.
   (Comparing against the stored text itself would fail on ended games,
   whose missing `Actions` reads back as an empty list.)
2. **Same members.** For the same documents, the new text has exactly the
   member names of the old text at every level, with `_id` → `Id` and
   `_t` → `$type`. This is what catches a computed member the new format
   would start writing, which check 1 cannot see.
3. **Everything recordings never contain.** The recordings are two-player
   games without auction on one map shape. A graph is built by reflection
   from the two root classes in which every reachable class is instantiated
   with non-default values (non-public setters included), every list is
   non-empty, and every polymorphic list holds one instance of each
   registered subclass (incomes inside a decision too); it goes through
   checks 1 and 2. `NullAction` and the notification classes are excluded.

Plus two small pins: every date read back is UTC with whole milliseconds;
`PendingDecision.PlayerId` is written although read-only properties are
skipped.

### 3. Switching over, in an order that never leaves the tests red

0. The new serializer exists beside the old one and the three checks pass.
1. One commit: the recordings are converted (for each recording's
   `created` line, each of the two documents becomes
   `new.Write(old.Read(text))`, nothing else in the file changes), and the
   data provider, the recorder, the tests' in-memory storage and the id
   generator switch to the new serializer. The replay test and all 1,354
   snapshot answers pass **unchanged**: they are the judge.
2. The old serializer, the `Bson*` attributes, `MongoEntity`, the
   `MongoDB.Bson` package, the proof tests that need both serializers and
   the converter are removed; the tests' own uses of `ObjectId` are
   replaced. The reflection check stays, as a round trip through the new
   format alone.
3. The local database is reset (`npm run supabase:reset`): until then a
   single old-format row makes the game lists fail as a whole. Recordings of
   local games made before this step (`.recordings/`, not in git) are in
   the old format and are deleted.

### 4. The other two packages

- The map loader (`MapService`) reads its map data file (a content file
  copied next to the executable) with `System.Text.Json`, reading names
  case-insensitively as Newtonsoft did. Before the switch, a golden file of
  what is loaded for every map shape is written with the current loader;
  a test compares the new loader's result with it.
- The one MoreLinq call in shipped code
  (`BescodsResearchProgressActionHandler`) relies on MoreLinq's `MinBy`
  returning **all** minimal elements; `System.Linq`'s `MinBy` returns one.
  It becomes "the minimum, then every element equal to it". The test
  project's only use is a dead `using`.

### 5. Checks

`Engine.Test` (including the tests against the local Supabase),
`Server.Test` (replay, snapshots, pushes), then for real: `api-smoke`,
`recording-smoke`, `npm run walk` and one `npm run walk:full` whose
recording replays.

### 6. Skills

`api-contract` (the database section: what the `state` column holds and
who writes it) and `local-dev` (the reset; old local recordings).

## Decisions the owner may want to revisit

- **Start fresh, again.** Local games made during steps 1 to 3 are dropped
  rather than converted. They are test games.
- **The stored format keeps C# names and class-name discriminators** rather
  than being redesigned. It is an internal format with one reader.
- **Newtonsoft stays in the test projects.**
- **Direct Postgres access is still undecided** and untouched here.

## Left to the builder

- The exact attributes on each class, found by the three checks rather than
  by reading 79 files.
- Where the id generator and the date converter live.
