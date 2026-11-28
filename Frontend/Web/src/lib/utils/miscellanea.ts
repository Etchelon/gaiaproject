import type { PlayerInfoDto } from '#lib/dto/interfaces.js';

export type Nullable<T> = T | null;

/** The picture of a user who chose no avatar. */
export const DEFAULT_AVATAR = '/assets/person.png';

export const assetUrl = (relativeUrl: string) => `/assets/Resources/${relativeUrl}`;

export const playerInitials = (player: PlayerInfoDto) => player.username.substring(0, 2);
