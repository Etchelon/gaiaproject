<script lang="ts">
	import AppPage from '#lib/components/AppPage.svelte';
	import ShellIcon from '#lib/components/ShellIcon.svelte';
	import { signOut } from '#lib/remote/auth.remote.js';
	import { getProfile, saveProfile } from '#lib/remote/profile.remote.js';
	import Input from '#lib/ui/Input.svelte';
	import { toast } from '#lib/ui/toast.js';
	import { DEFAULT_AVATAR } from '#lib/utils/miscellanea.js';

	const profile = $derived(await getProfile());
	const { avatar, username, firstName, lastName } = saveProfile.fields;
	const picture = $derived(avatar.value()?.trim() || profile.avatar);
	// on a phone the side menu is hidden: signing out happens here
	const signOutForm = signOut.for('profile');

	const enhanced = saveProfile.enhance(async (form) => {
		try {
			if (await form.submit()) toast.success('Profile updated!');
		} catch (e) {
			toast.error((e as { message?: string })?.message ?? 'The profile could not be saved.');
		}
	});
</script>

<AppPage title="Profile">
	<div class="flex max-w-3xl flex-col gap-3.5">
		{#if profile.isNew}
			<p class="hud hud-gold p-4">It's your first login, you should choose a username and provide other information to compile your profile</p>
		{/if}
		<form {...enhanced} class="hud flex flex-col gap-6 p-5 sm:flex-row sm:items-start">
			<img src={picture} alt="" class="size-36 self-center rounded-full object-cover sm:self-start" />
			<div class="flex flex-1 flex-col gap-3.5">
				<Input label="Choose an avatar" {...avatar.as('text', profile.avatar === DEFAULT_AVATAR ? '' : profile.avatar)} issues={avatar.issues()} />
				<Input label="Choose your username" {...username.as('text', profile.username)} issues={username.issues()} />
				<div class="grid gap-3.5 sm:grid-cols-2">
					<Input label="Your first name" {...firstName.as('text', profile.firstName)} issues={firstName.issues()} />
					<Input label="Your last name" {...lastName.as('text', profile.lastName)} issues={lastName.issues()} />
				</div>
				<button type="submit" class="btn btn-primary self-end px-6" disabled={saveProfile.pending > 0}>Save</button>
			</div>
		</form>
		<form {...signOutForm} class="lg:hidden">
			<button type="submit" class="btn btn-outline w-full"><ShellIcon name="sign-out" class="size-5" />Sign out</button>
		</form>
	</div>
</AppPage>
