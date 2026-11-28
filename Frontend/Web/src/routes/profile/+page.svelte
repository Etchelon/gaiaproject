<script lang="ts">
	import Page from '#lib/components/Page.svelte';
	import { getProfile, saveProfile } from '#lib/remote/profile.remote.js';
	import Button from '#lib/ui/Button.svelte';
	import Input from '#lib/ui/Input.svelte';
	import { toast } from '#lib/ui/toast.js';
	import { DEFAULT_AVATAR } from '#lib/utils/miscellanea.js';

	const profile = $derived(await getProfile());
	const { avatar, username, firstName, lastName } = saveProfile.fields;
	const picture = $derived(avatar.value()?.trim() || profile.avatar);

	const enhanced = saveProfile.enhance(async (form) => {
		try {
			if (await form.submit()) toast.success('Profile updated!');
		} catch (e) {
			toast.error((e as { message?: string })?.message ?? 'The profile could not be saved.');
		}
	});
</script>

<Page title="Profile">
	<div class="p-1 md:p-3">
		<div class="lg:container lg:mx-auto">
			{#if profile.isNew}
				<p class="m-3 rounded bg-ion-dark p-3 text-surface">
					It's your first login, you should choose a username and provide other information to compile your profile
				</p>
			{/if}
			<form id="profile" {...enhanced} class="flex flex-col items-center">
				<img src={picture} alt="" class="mb-2 size-[200px] rounded-full object-cover md:mb-4" />
				<div class="self-stretch">
					<Input label="Choose an avatar" {...avatar.as('text', profile.avatar === DEFAULT_AVATAR ? '' : profile.avatar)} issues={avatar.issues()} />
					<Input label="Choose your username" {...username.as('text', profile.username)} issues={username.issues()} />
					<Input label="Your first name" {...firstName.as('text', profile.firstName)} issues={firstName.issues()} />
					<Input label="Your last name" {...lastName.as('text', profile.lastName)} issues={lastName.issues()} />
				</div>
			</form>
		</div>
	</div>
	{#snippet footer()}
		<div class="flex justify-end p-1">
			<Button type="submit" form="profile" fill="clear" disabled={saveProfile.pending > 0}>Save</Button>
		</div>
	{/snippet}
</Page>
