import type { Attachment } from 'svelte/attachments';
import type { SvelteSet } from 'svelte/reactivity';

/** What a marked element reads from the page's move player (store.animation) */
export interface AnimationMarks {
	glowing: SvelteSet<string>;
	outlined: SvelteSet<string>;
	hidden: SvelteSet<string>;
}

// The game page's move player, given by the animation layer while it is mounted (in the browser only): an attachment
// runs outside component initialisation, where the page's context cannot be read.
let marks = $state<AnimationMarks | null>(null);

/** The animation layer gives its move player to the marked elements; the returned function takes it back. */
export function provideAnimationMarks(player: AnimationMarks): () => void {
	marks = player;
	return () => {
		if (marks === player) marks = null;
	};
}

const toggle = (node: HTMLElement, name: string, on: boolean) => {
	if (on) node.setAttribute(name, '');
	else node.removeAttribute(name);
};

/**
 * Marks a board element with its key (`data-anim`) and keeps its `data-glow`, `data-outline` and `data-anim-hidden`
 * attributes in step with the move player. Attributes, not classes: Svelte rewrites a dynamic `class`.
 */
export function animTarget(key: string): Attachment<HTMLElement> {
	return (node) => {
		node.dataset.anim = key;

		$effect(() => toggle(node, 'data-outline', marks?.outlined.has(key) ?? false));
		$effect(() => toggle(node, 'data-anim-hidden', marks?.hidden.has(key) ?? false));
		$effect(() => {
			const on = marks?.glowing.has(key) ?? false;
			node.removeAttribute('data-glow');
			if (!on) return;
			// a glow given again starts over: the attribute comes back after a style recalculation
			void node.offsetWidth;
			node.setAttribute('data-glow', '');
		});

		return () => {
			for (const name of ['data-anim', 'data-glow', 'data-outline', 'data-anim-hidden']) node.removeAttribute(name);
		};
	};
}
