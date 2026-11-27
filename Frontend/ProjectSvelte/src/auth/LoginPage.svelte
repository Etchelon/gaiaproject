<script lang="ts">
	import Page from "$components/Page.svelte";
	import { push } from "svelte-spa-router";
	import { getAppContext } from "../app/App.context";

	const { auth } = getAppContext();
	const { isAuthenticated, requestLoginLink } = auth;
	const supabaseUrl: string = import.meta.env.VITE_SUPABASE_URL;
	const isLocal = /^https?:\/\/(127\.0\.0\.1|localhost)([:/]|$)/.test(supabaseUrl);

	let email = "";
	let busy = false;
	let sent = false;
	let errorMessage = "";

	$: if ($isAuthenticated) {
		push("/");
	}

	const onInput = (evt: any) => (email = evt.target.value ?? "");

	const submit = async () => {
		busy = true;
		sent = false;
		errorMessage = "";
		try {
			await requestLoginLink(email.trim());
			sent = true;
		} catch (e) {
			errorMessage = (e as Error).message;
		} finally {
			busy = false;
		}
	};
</script>

<Page title="Login">
	<div class="ion-padding">
		<ion-item>
			<ion-label class="gaia-font" position="stacked">Your email</ion-label>
			<ion-input type="email" value={email} on:ionInput={onInput} />
		</ion-item>
		<ion-button class="my-3" expand="block" disabled={busy || email.trim() === ""} on:click={submit}>
			<ion-label class="gaia-font">Send me a sign-in link</ion-label>
		</ion-button>
		{#if sent}
			<ion-text color="success">
				<p>Check your inbox for the sign-in link.</p>
				{#if isLocal}
					<p>Local development: open http://127.0.0.1:54324</p>
				{/if}
			</ion-text>
		{/if}
		{#if errorMessage}
			<ion-text color="danger">
				<p>{errorMessage}</p>
			</ion-text>
		{/if}
	</div>
</Page>
