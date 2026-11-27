import type { UserInfoDto } from "$dto/interfaces";
import type { HttpClient } from "$utils/http-client";
import type { HubClient } from "$utils/hub-client";
import { toastController } from "@ionic/core/components";
import type { User } from "@supabase/supabase-js";
import { isNil } from "lodash";
import { push } from "svelte-spa-router";
import { derived, get, Readable, Writable, writable } from "svelte/store";
import type { Database } from "../supabase/db";
import type { TypedSupabaseClient } from "../supabase/types";

export type OnRedirectCallback = (appState?: any) => void;

export interface IAuthService {
	isLoading: Writable<boolean>;
	user: Writable<UserInfoDto | undefined>;
	isAuthenticated: Readable<boolean>;
	loggedUser: Readable<UserInfoDto | undefined>;
	email: Readable<string | undefined>;
	hasProfile: Readable<boolean>;
	error: Writable<Error | null>;
	login(): void;
	requestLoginLink(email: string): Promise<void>;
	logout(): Promise<void>;
	updateUser(user: UserInfoDto): void;
	saveProfile(profile: UserInfoDto): Promise<void>;
}

export class AuthService implements IAuthService {
	isLoading = writable(true);
	private supabaseUser = writable<User | undefined>();
	user = writable<UserInfoDto | undefined>();
	isAuthenticated = derived(this.supabaseUser, $user => !isNil($user));
	email = derived(this.supabaseUser, $user => $user?.email);
	hasProfile = derived(this.user, $user => !isNil($user));
	loggedUser = derived([this.supabaseUser, this.user], ([$supabaseUser, $user]) => {
		if (!$supabaseUser) {
			return undefined;
		}

		return (
			$user ?? {
				id: $supabaseUser.id,
				username: "",
				avatar: "/assets/person.png",
				firstName: "",
				lastName: "",
				memberSince: $supabaseUser.created_at,
			}
		);
	});
	error = writable<Error | null>(null);
	private handledUserId: string | undefined;
	private firstLoginShown = false;

	constructor(private readonly supabase: TypedSupabaseClient, private readonly http: HttpClient, private readonly hub: HubClient) {}

	updateUser(user: UserInfoDto): void {
		this.user.set(user);
	}

	saveProfile = async (profile: UserInfoDto) => {
		const su = get(this.supabaseUser);
		if (!su) {
			throw new Error("Not authenticated!");
		}

		const avatar = profile.avatar?.trim();
		const row: Database["public"]["Tables"]["profiles"]["Insert"] = {
			id: su.id,
			username: profile.username.trim(),
			first_name: profile.firstName,
			last_name: profile.lastName,
			avatar_url: avatar && avatar !== "/assets/person.png" ? avatar : null,
		};
		const { error } = await this.supabase.from("profiles").upsert(row);
		if (error) {
			throw new Error(error.code === "23505" ? "That username is already taken." : error.message);
		}

		this.updateUser({ ...profile, id: su.id, username: row.username, avatar: row.avatar_url ?? "/assets/person.png" });
	};

	initializeSupabase = () => {
		const tokenFactory = async () => (await this.supabase.auth.getSession()).data.session?.access_token ?? null;
		this.http.setBearerTokenFactory(tokenFactory);
		this.hub.setBearerTokenFactory(tokenFactory);

		this.supabase.auth.onAuthStateChange((event, session) => {
			this.isLoading.set(false);
			if (session && (event === "INITIAL_SESSION" || event === "SIGNED_IN" || event === "TOKEN_REFRESHED")) {
				this.supabaseUser.set(session.user);
				if (event !== "TOKEN_REFRESHED" && session.user.id !== this.handledUserId) {
					this.handledUserId = session.user.id;
					// supabase-js can deadlock when one of its own calls is awaited inside this callback.
					setTimeout(() => void this.fetchUserInfo(), 0);
				}
			} else if (event === "SIGNED_OUT" || (event === "INITIAL_SESSION" && !session)) {
				this.handledUserId = undefined;
				this.firstLoginShown = false;
				this.supabaseUser.set(undefined);
				this.user.set(void 0);
			}
		});
	};

	login = () => {
		push("/login");
	};

	requestLoginLink = async (email: string) => {
		const { error } = await this.supabase.auth.signInWithOtp({ email, options: { emailRedirectTo: window.location.origin } });
		if (error) {
			throw new Error(error.message);
		}
	};

	logout = async () => {
		await this.supabase.auth.signOut();
	};

	private fetchUserInfo = async () => {
		const su = get(this.supabaseUser);
		if (!su) {
			return;
		}

		const { data: profile, error } = await this.supabase.from("profiles").select("*").eq("id", su.id).maybeSingle();
		if (get(this.supabaseUser)?.id !== su.id) {
			return;
		}

		if (error) {
			this.handledUserId = undefined;
			this.error.set(new Error(error.message));
			return;
		}

		this.user.set(profile ? fromDbProfile(profile) : void 0);
		if (profile || this.firstLoginShown) {
			return;
		}

		this.firstLoginShown = true;
		const snack = await toastController.create({
			message: "It's your first login, you should choose a username and provide other information to compile your profile",
		});
		await snack.present();
		push("/profile");
	};
}

function fromDbProfile(profile: Database["public"]["Tables"]["profiles"]["Row"]): UserInfoDto {
	return {
		id: profile.id,
		avatar: profile.avatar_url ?? "/assets/person.png",
		username: profile.username,
		firstName: profile.first_name ?? "",
		lastName: profile.last_name ?? "",
		memberSince: new Date().toISOString(),
	};
}
