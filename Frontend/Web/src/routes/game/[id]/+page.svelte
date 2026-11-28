<script lang="ts">
	import { page } from '$app/state';
	import Page from '#lib/components/Page.svelte';
</script>

<!-- A placeholder until the game page is ported (Task 3): the lists and the new-game page lead here. -->
<Page title="Game">
	<p class="p-4" data-game-id={page.params.id}>The game {page.params.id} was created. Its page is not ready yet.</p>
</Page>
