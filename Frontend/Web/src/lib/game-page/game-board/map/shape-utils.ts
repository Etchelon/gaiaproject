// The geometry of the map's hexes and sector tiles.

export const hexWidth = (height: number) => height / Math.cos(Math.PI / 6);
export const hexHeight = (width: number) => width * Math.cos(Math.PI / 6);
export const hexSide = (width: number) => width * Math.sin(Math.PI / 6);
export const hexSpike = (width: number) => (width - hexSide(width)) / 2;
