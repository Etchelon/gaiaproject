<script lang="ts">
	let { message }: { message: string } = $props();
</script>

<div class="flex items-center bg-white px-4 py-2 text-xl text-black">
	<p class="gaia-font my-1 min-w-0 flex-auto text-center text-base break-words text-gray-900">{message}</p>
</div>
