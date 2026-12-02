<script lang="ts">
	import type { GameLogDto } from '#lib/dto/interfaces.js';
	import PlayerLog from './PlayerLog.svelte';
	import SystemLog from './SystemLog.svelte';

	let { log, canRollback, doRollback }: { log: GameLogDto; canRollback: boolean; doRollback: (actionId: number) => void | Promise<void> } = $props();
</script>

{#if log.isSystem}
	<SystemLog message={log.message} events={log.events ?? []} subLogs={log.subLogs} />
{:else}
	<PlayerLog {log} {canRollback} {doRollback} />
{/if}
