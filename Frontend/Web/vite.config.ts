import tailwindcss from '@tailwindcss/vite';
import adapter from '@sveltejs/adapter-node';
import { sveltekit } from '@sveltejs/kit/vite';
import { defineConfig } from 'vite';

export default defineConfig({
	plugins: [
		tailwindcss(),
		sveltekit({
			adapter: adapter(),
			// Remote functions and await in components are still experimental (SvelteKit 3, Svelte 5).
			experimental: { remoteFunctions: true },
			compilerOptions: {
				experimental: { async: true },
				// Force runes mode for the project, except for libraries. Can be removed in svelte 6.
				runes: ({ filename }) => (filename.split(/[/\\]/).includes('node_modules') ? undefined : true)
			}
		})
	],
	// The old site has 3000 until the switch-over; never 5000 (macOS AirPlay).
	server: { port: 3001, strictPort: true },
	preview: { port: 3001, strictPort: true }
});
