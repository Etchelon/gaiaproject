<script lang="ts">
	import { logIn } from "ionicons/icons";
	import { logOut } from "ionicons/icons";
	import { getAppContext } from "../app/App.context";

	const { auth } = getAppContext();
	const { isAuthenticated, user, email, login, logout } = auth;
</script>

{#if $isAuthenticated}
	<ion-item lines="none">
		<ion-avatar slot="start">
			<ion-img src={$user?.avatar ?? "/assets/person.png"} alt="AVT" />
		</ion-avatar>
		<ion-label>
			<h2>{$user?.username || $email}</h2>
			<p>
				<a href="#/profile">Manage profile</a>
			</p>
		</ion-label>
		<ion-button slot="end" fill="none" on:click={logout}>
			<ion-icon slot="icon-only" icon={logOut} />
		</ion-button>
	</ion-item>
{:else}
	<ion-item lines="none" on:click={() => login()}>
		<ion-label>
			<h2>Anonymous user</h2>
			<p>Login to use all the features</p>
		</ion-label>
		<ion-button slot="end" fill="none">
			<ion-icon slot="icon-only" icon={logIn} />
		</ion-button>
	</ion-item>
{/if}
