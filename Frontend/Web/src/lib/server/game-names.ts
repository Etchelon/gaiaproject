// Random game names: space-flavoured, readable, two or three words. Kept on the server so the browser never downloads
// the word lists.

const adjectives = [
	'Silent', 'Distant', 'Golden', 'Crimson', 'Hidden', 'Frozen', 'Burning', 'Quiet', 'Restless', 'Ancient',
	'Bright', 'Hollow', 'Lunar', 'Solar', 'Stellar', 'Cosmic', 'Wandering', 'Fading', 'Rising', 'Silver',
	'Amber', 'Violet', 'Scarlet', 'Azure', 'Emerald', 'Gentle', 'Fierce', 'Lonely', 'Patient', 'Radiant',
	'Shimmering', 'Drifting', 'Eternal', 'Forgotten', 'Boundless', 'Obsidian', 'Velvet', 'Twilight', 'Gilded', 'Midnight',
	'Wild', 'Sleepy'
];

const nouns = [
	'Horizon', 'Voyage', 'Harvest', 'Frontier', 'Beacon', 'Garden', 'Orbit', 'Comet', 'Nebula', 'Meteor',
	'Compass', 'Lantern', 'Harbor', 'Citadel', 'Pilgrim', 'Colony', 'Outpost', 'Tide', 'Echo', 'Whisper',
	'Dawn', 'Dusk', 'Eclipse', 'Aurora', 'Galaxy', 'Cluster', 'Signal', 'Odyssey', 'Embassy', 'Monolith',
	'Reverie', 'Expanse', 'Drifter', 'Gambit', 'Covenant', 'Archive', 'Sanctuary', 'Crossing', 'Legacy', 'Relic'
];

// single words with no digits: "Alpha Centauri" or "Gliese 581" would break the shape of the patterns
const stars = [
	'Vega', 'Altair', 'Rigel', 'Sirius', 'Antares', 'Betelgeuse', 'Polaris', 'Arcturus', 'Capella', 'Aldebaran',
	'Deneb', 'Procyon', 'Spica', 'Regulus', 'Canopus', 'Fomalhaut', 'Castor', 'Pollux', 'Bellatrix', 'Mizar',
	'Alcor', 'Algol', 'Mira', 'Achernar', 'Hadar', 'Shaula', 'Sargas', 'Alnitak', 'Saiph', 'Thuban',
	'Rasalhague', 'Albireo'
];

const pick = <T>(items: readonly T[], random: () => number) => items[Math.floor(random() * items.length)];

/** A random game name: "<Adjective> <Noun>", "<Noun> of <Star>" or "<Adjective> <Star> <Noun>". */
export function randomGameName(random: () => number = Math.random): string {
	const pattern = Math.floor(random() * 3);
	if (pattern === 0) return `${pick(adjectives, random)} ${pick(nouns, random)}`;
	if (pattern === 1) return `${pick(nouns, random)} of ${pick(stars, random)}`;
	return `${pick(adjectives, random)} ${pick(stars, random)} ${pick(nouns, random)}`;
}
