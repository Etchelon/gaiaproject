import type { Identifier } from '#lib/utils/miscellanea.js';
import { InteractiveElementState, type InteractiveElementType } from '#lib/utils/types.js';
import type { GamePageStore } from './GamePage.store.svelte.js';

export interface InteractionState {
	clickable: boolean;
	selected: boolean;
	notes?: string;
	colors?: string[];
	dimmed: boolean;
}

/**
 * Whether a board element is clickable or selected in the move being built. An element of a player's own area
 * (playerId given) is never clickable for another viewer. Read it in a $derived: it follows the store.
 */
export function interactionState(store: GamePageStore, type: InteractiveElementType, id: Identifier, playerId?: string): InteractionState {
	if (playerId !== undefined && playerId !== store.currentUserId) return { clickable: false, selected: false, dimmed: false };

	const element = store.interactiveElements.find((el) => el.type === type && el.id === id);
	const state = element?.state ?? InteractiveElementState.Disabled;
	return {
		clickable: state === InteractiveElementState.Enabled,
		selected: state === InteractiveElementState.Selected,
		notes: element?.notes,
		colors: element?.colors,
		dimmed: element?.dimmed ?? false
	};
}

/** The viewer is online when their channel is subscribed; another user, when the channel's presence lists them. */
export function isOnline(store: GamePageStore, playerId: string): boolean {
	return playerId === store.currentUserId ? store.connectionState === 'connected' : store.onlineUsers.includes(playerId);
}
