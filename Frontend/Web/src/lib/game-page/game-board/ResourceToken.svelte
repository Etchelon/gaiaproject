<script lang="ts">
	import { assetUrl } from '#lib/utils/miscellanea.js';

	let { type = '', imageUrl, scale = 1 }: { type?: string; imageUrl?: string; scale?: number } = $props();
</script>

<img class="object-cover" style:transform={`scale(${scale})`} src={assetUrl(imageUrl ?? `Markers/${type}.webp`)} alt={type} />
