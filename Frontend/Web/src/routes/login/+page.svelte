<script lang="ts">
	import { PUBLIC_SUPABASE_URL } from '$app/env/public';
	import { page } from '$app/state';
	import Page from '#lib/components/Page.svelte';
	import { requestSignInLink } from '#lib/remote/auth.remote.js';
	import Button from '#lib/ui/Button.svelte';
	import Input from '#lib/ui/Input.svelte';

	const isLocal = /^https?:\/\/(127\.0\.0\.1|localhost)([:/]|$)/.test(PUBLIC_SUPABASE_URL);
	const { email } = requestSignInLink.fields;
</script>

<Page title="Login">
	<form {...requestSignInLink} class="p-4">
		<Input label="Your email" {...email.as('email')} autocomplete="email" required issues={email.issues()} />
		<Button type="submit" expand class="my-3" disabled={requestSignInLink.pending > 0}>Send me a sign-in link</Button>
		{#if requestSignInLink.result?.sent}
			<div class="text-ion-success">
				<p>Check your inbox for the sign-in link.</p>
				{#if isLocal}<p>Local development: open http://127.0.0.1:54324</p>{/if}
			</div>
		{/if}
		{#each requestSignInLink.fields.allIssues()?.filter((i) => !email.issues()?.includes(i)) ?? [] as issue (issue.message)}
			<p class="text-ion-danger">{issue.message}</p>
		{/each}
		{#if page.url.searchParams.get('error') === 'link'}
			<p class="text-ion-danger">That sign-in link is not valid any more: ask for a new one.</p>
		{/if}
	</form>
</Page>
