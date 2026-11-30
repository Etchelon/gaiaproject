import { createContext } from 'svelte';
import type { Identifier } from '#lib/utils/miscellanea.js';
import type { InteractiveElementType } from '#lib/utils/types.js';
import type { GamePageStore } from './store/GamePage.store.svelte.js';

/** What the game page shares with its components. */
export interface GamePageContext {
	id: string;
	store: GamePageStore;
	/** asks for a fetch of the game; own: after the page's own action or rollback was answered as handled */
	requestFetch: (own?: boolean) => void;
	/** a clickable board element was clicked: the page hands it to the move being built */
	elementSelected: (id: Identifier, type: InteractiveElementType) => void;
	/** the mouse entered (or left, id null) a clickable board element: the page hands it to the move being built */
	elementHovered: (id: Identifier | null, type: InteractiveElementType) => void;
}

export const [getGamePageContext, setGamePageContext] = createContext<GamePageContext>();
