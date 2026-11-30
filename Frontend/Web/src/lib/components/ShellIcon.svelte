<script lang="ts" module>
	// The line icons of the deep-space pages (menu, tab bar, buttons), viewBox 0 0 24 24.
	const paths = {
		menu: 'M4 6h16M4 12h16M4 18h16',
		home: 'M3 11l9-8 9 8v10a1 1 0 0 1-1 1h-5v-7H9v7H4a1 1 0 0 1-1-1z',
		games: 'M4 5h16v4H4zM4 11h16v4H4zM4 17h10v3H4z',
		browse: 'M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20zm0 0c3 3 3 17 0 20M12 2c-3 3-3 17 0 20M2 12h20',
		profile: 'M12 12a5 5 0 1 0 0-10 5 5 0 0 0 0 10zm-8 10c0-4 4-7 8-7s8 3 8 7',
		plus: 'M12 5v14M5 12h14',
		minus: 'M5 12h14',
		search: 'M11 4a7 7 0 1 0 0 14 7 7 0 0 0 0-14zM20 20l-4-4',
		close: 'M6 6l12 12M18 6L6 18',
		dice: 'M5 3h14a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2zM8.5 8.5h.01M15.5 8.5h.01M12 12h.01M8.5 15.5h.01M15.5 15.5h.01',
		cog: 'M12 15a3 3 0 1 0 0-6 3 3 0 0 0 0 6zM12 6a6 6 0 1 0 0 12 6 6 0 0 0 0-12zM12 2v4M12 18v4M2 12h4M18 12h4M4.9 4.9l2.8 2.8M16.3 16.3l2.8 2.8M19.1 4.9l-2.8 2.8M7.7 16.3l-2.8 2.8',
		'sign-in': 'M10 4H5v16h5M14 8l4 4-4 4M18 12H8',
		'sign-out': 'M15 4h4v16h-4M10 8l-4 4 4 4M6 12h10'
	};

	export type ShellIconName = keyof typeof paths;
</script>

<script lang="ts">
	let { name, class: className = 'size-5' }: { name: ShellIconName; class?: string } = $props();
</script>

<svg
	class="shrink-0 {className}"
	viewBox="0 0 24 24"
	fill="none"
	stroke="currentColor"
	stroke-width="1.8"
	stroke-linecap="round"
	stroke-linejoin="round"
	aria-hidden="true"><path d={paths[name]} /></svg
>
