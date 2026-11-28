<script lang="ts">
	import { getSignedInUser, signOut } from '#lib/remote/auth.remote.js';
	import Button from '#lib/ui/Button.svelte';
	import Icon from '#lib/ui/Icon.svelte';
	import ListItem from '#lib/ui/ListItem.svelte';

	/** distinguishes the two places the menu is rendered (side panel and drawer), for the sign-out form */
	let { placement }: { placement: 'panel' | 'drawer' } = $props();

	const user = $derived(await getSignedInUser());
	const signOutForm = $derived(signOut.for(placement));
</script>

<!-- The side menu: the site's name, the pages, and who is signed in. -->
<nav class="flex h-full flex-col bg-surface-raised" aria-label="Menu">
	<div class="flex h-14 shrink-0 items-center border-b border-line px-2">
		<a href="/" class="gaia-font w-full px-2 text-xl text-on-surface no-underline">Gaia Project</a>
	</div>
	<div class="min-h-0 flex-1 overflow-y-auto">
		{#if user}
			<ListItem href="/games" lines="full"><span class="gaia-font">Games</span></ListItem>
		{/if}
	</div>
	<div class="shrink-0 border-t border-line">
		{#if user}
			<ListItem lines="none">
				{#snippet start()}
					<img src={user.avatar} alt="" class="size-10 rounded-full object-cover" />
				{/snippet}
				<p class="ellipsify">{user.username || user.email}</p>
				<a href="/profile" class="text-sm text-on-surface-muted no-underline">Manage profile</a>
				{#snippet end()}
					<form {...signOutForm}>
						<Button type="submit" fill="clear" color="dark" icon aria-label="Sign out"><Icon name="log-out" /></Button>
					</form>
				{/snippet}
			</ListItem>
		{:else}
			<ListItem href="/login" lines="none">
				<p>Anonymous user</p>
				<p class="text-sm text-on-surface-muted">Login to use all the features</p>
				{#snippet end()}
					<Icon name="log-in" class="mx-2 size-6" />
				{/snippet}
			</ListItem>
		{/if}
	</div>
</nav>
