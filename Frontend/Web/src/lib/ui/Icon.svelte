<script lang="ts" module>
	// The few icons the site uses, inlined from Ionicons (MIT), viewBox 0 0 512 512. Add one by copying its path.
	const paths = {
		menu: 'M64 384h384v-42.67H64zm0-106.67h384v-42.66H64zM64 128v42.67h384V128z',
		'log-in':
			'M392 80H232a56.06 56.06 0 00-56 56v104h153.37l-52.68-52.69a16 16 0 0122.62-22.62l80 80a16 16 0 010 22.62l-80 80a16 16 0 01-22.62-22.62L329.37 272H176v104c0 32.05 33.79 56 64 56h152a56.06 56.06 0 0056-56V136a56.06 56.06 0 00-56-56zM80 240a16 16 0 000 32h96v-32z',
		'log-out':
			'M160 256a16 16 0 0116-16h144V136c0-32-33.79-56-64-56H104a56.06 56.06 0 00-56 56v240a56.06 56.06 0 0056 56h160a56.06 56.06 0 0056-56V272H176a16 16 0 01-16-16zM459.31 244.69l-80-80a16 16 0 00-22.62 22.62L409.37 240H320v32h89.37l-52.68 52.69a16 16 0 1022.62 22.62l80-80a16 16 0 000-22.62z'
	};

	export type IconName = keyof typeof paths;
</script>

<script lang="ts">
	let { name, class: className = 'size-6' }: { name: IconName; class?: string } = $props();
</script>

<svg class="shrink-0 {className}" viewBox="0 0 512 512" fill="currentColor" aria-hidden="true"><path d={paths[name]} /></svg>
