<script lang="ts" module>
	// The few icons the site uses, inlined from Ionicons (MIT), viewBox 0 0 512 512. Add one by copying its path.
	const paths = {
		menu: 'M64 384h384v-42.67H64zm0-106.67h384v-42.66H64zM64 128v42.67h384V128z',
		'log-in':
			'M392 80H232a56.06 56.06 0 00-56 56v104h153.37l-52.68-52.69a16 16 0 0122.62-22.62l80 80a16 16 0 010 22.62l-80 80a16 16 0 01-22.62-22.62L329.37 272H176v104c0 32.05 33.79 56 64 56h152a56.06 56.06 0 0056-56V136a56.06 56.06 0 00-56-56zM80 240a16 16 0 000 32h96v-32z',
		'log-out':
			'M160 256a16 16 0 0116-16h144V136c0-32-33.79-56-64-56H104a56.06 56.06 0 00-56 56v240a56.06 56.06 0 0056 56h160a56.06 56.06 0 0056-56V272H176a16 16 0 01-16-16zM459.31 244.69l-80-80a16 16 0 00-22.62 22.62L409.37 240H320v32h89.37l-52.68 52.69a16 16 0 1022.62 22.62l80-80a16 16 0 000-22.62z',
		'checkmark-circle':
			'M256 48C141.31 48 48 141.31 48 256s93.31 208 208 208 208-93.31 208-208S370.69 48 256 48zm108.25 138.29l-134.4 160a16 16 0 01-12 5.71h-.27a16 16 0 01-11.89-5.3l-57.6-64a16 16 0 1123.78-21.4l45.29 50.32 122.59-145.91a16 16 0 0124.5 20.58z',
		'caret-forward': 'M190.06 414l163.12-139.78a24 24 0 000-36.44L190.06 98c-15.57-13.34-39.62-2.28-39.62 18.22v279.6c0 20.5 24.05 31.56 39.62 18.18z',
		// the "-outline" icons are drawn with a stroke, not filled
		'add-outline': 'M256 112v288M400 256H112',
		'time-outline': 'M256 64C150 64 64 150 64 256s86 192 192 192 192-86 192-192S362 64 256 64zM256 128v144h96',
		'checkmark-done-outline': 'M464 128L240 384l-96-96M144 384l-96-96M368 128L232 284',
		'trash-bin-outline':
			'M432 144l-28.67 275.74A32 32 0 01371.55 448H140.46a32 32 0 01-31.78-28.26L80 144M48 64h416a16 16 0 0116 16v48a16 16 0 01-16 16H48a16 16 0 01-16-16V80a16 16 0 0116-16zM312 240L200 352M312 352L200 240'
	};

	export type IconName = keyof typeof paths;
</script>

<script lang="ts">
	let { name, class: className = 'size-6' }: { name: IconName; class?: string } = $props();
</script>

<svg
	class="shrink-0 {className}"
	viewBox="0 0 512 512"
	fill={name.endsWith('-outline') ? 'none' : 'currentColor'}
	stroke={name.endsWith('-outline') ? 'currentColor' : undefined}
	stroke-width="32"
	stroke-linecap="round"
	stroke-linejoin="round"
	aria-hidden="true"
><path d={paths[name]} /></svg>
