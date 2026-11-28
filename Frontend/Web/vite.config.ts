import tailwindcss from '@tailwindcss/vite';
import adapterNode from '@sveltejs/adapter-node';
import adapterVercel from '@sveltejs/adapter-vercel';
import { sveltekit } from '@sveltejs/kit/vite';
import { defineConfig } from 'vite';

// Vercel's build sets VERCEL; every other build (local proofs, `node build`) is the Node build.
const adapter = process.env.VERCEL
	? // Node.js runtime (the build's Node version), Dublin: next to Supabase (eu-west-1) and the C# server (europe-west1).
		adapterVercel({ regions: ['dub1'] })
	: adapterNode();

export default defineConfig({
	plugins: [
		tailwindcss(),
		sveltekit({
			adapter,
			// Remote functions and await in components are still experimental (SvelteKit 3, Svelte 5).
			experimental: { remoteFunctions: true },
			compilerOptions: {
				experimental: { async: true },
				// Force runes mode for the project, except for libraries. Can be removed in svelte 6.
				runes: ({ filename }) => (filename.split(/[/\\]/).includes('node_modules') ? undefined : true)
			}
		})
	],
	// Never 5000 (macOS AirPlay).
	server: { port: 3000, strictPort: true },
	preview: { port: 3000, strictPort: true }
});
