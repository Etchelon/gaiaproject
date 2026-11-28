import { createContext } from 'svelte';

/** The shell's state shared by the root layout and the pages: whether the side menu (drawer) is open. */
export interface Shell {
	menuOpen: boolean;
}

export const [getShell, setShell] = createContext<Shell>();
