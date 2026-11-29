# Coverage exceptions

Engine members the rule tests do not cover, each with the reason. `pnpm rules:coverage` compares this table with the real report: an uncovered member missing here, or a listed member that is now fully covered, fails the run.

Reason is one of `dead` (nothing reaches it), `not a rule` (plumbing, serialization, display), `known bug` (reached only by a test marked KnownBug). Member is the C# member name as written in source (`HandleAction`; the property getter `get_ActivePlayerId` is `ActivePlayerId`; constructors `.ctor`). File is relative to `Backend/Libraries/Engine`.

| File | Member | Reason | Note |
|------|--------|--------|------|
