<script lang="ts">
	import { PUBLIC_SUPABASE_URL } from '$app/env/public';
	import { page } from '$app/state';
	import AppPage from '#lib/components/AppPage.svelte';
	import { requestSignInLink } from '#lib/remote/auth.remote.js';
	import Input from '#lib/ui/Input.svelte';

	const isLocal = /^https?:\/\/(127\.0\.0\.1|localhost)([:/]|$)/.test(PUBLIC_SUPABASE_URL);
	const { email } = requestSignInLink.fields;
</script>

<AppPage title="Sign in">
	<form {...requestSignInLink} class="hud flex max-w-md flex-col gap-4 p-5">
		<p class="text-sm text-nebula">We email you a link: open it to sign in. No password needed.</p>
		<Input label="Your email" {...email.as('email')} autocomplete="email" required issues={email.issues()} />
		<button type="submit" class="btn btn-primary" disabled={requestSignInLink.pending > 0}>Send me a sign-in link</button>
		{#if requestSignInLink.result?.sent}
			<div class="text-sm text-gaia">
				<p>Check your inbox for the sign-in link.</p>
				{#if isLocal}<p>Local development: open http://127.0.0.1:54324</p>{/if}
			</div>
		{/if}
		{#each requestSignInLink.fields.allIssues()?.filter((i) => !email.issues()?.includes(i)) ?? [] as issue (issue.message)}
			<p class="text-sm text-alert">{issue.message}</p>
		{/each}
		{#if page.url.searchParams.get('error') === 'link'}
			<p class="text-sm text-alert">That sign-in link is not valid any more: ask for a new one.</p>
		{/if}
	</form>
</AppPage>
