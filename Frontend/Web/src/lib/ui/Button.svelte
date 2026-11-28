<script lang="ts">
	import { Button, type ButtonRootProps } from 'bits-ui';

	type Fill = 'solid' | 'clear' | 'outline';
	type Color = 'primary' | 'secondary' | 'danger' | 'medium' | 'dark';
	type Props = ButtonRootProps & {
		fill?: Fill;
		color?: Color;
		/** full width, like Ionic's expand="block" */
		expand?: boolean;
		/** a round button holding only an icon (give it an aria-label) */
		icon?: boolean;
	};

	let { fill = 'solid', color = 'primary', expand = false, icon = false, class: className = '', children, ...rest }: Props = $props();

	const colors: Record<Fill, Record<Color, string>> = {
		solid: {
			primary: 'bg-ion-primary text-white hover:bg-ion-primary-shade',
			secondary: 'bg-ion-secondary text-white hover:brightness-95',
			danger: 'bg-ion-danger text-white hover:brightness-95',
			medium: 'bg-ion-medium text-white hover:brightness-95',
			dark: 'bg-ion-dark text-surface hover:brightness-110'
		},
		clear: {
			primary: 'text-ion-primary hover:bg-ion-primary/10',
			secondary: 'text-ion-secondary hover:bg-ion-secondary/10',
			danger: 'text-ion-danger hover:bg-ion-danger/10',
			medium: 'text-ion-medium hover:bg-ion-medium/10',
			dark: 'text-ion-dark hover:bg-ion-dark/10'
		},
		outline: {
			primary: 'border border-ion-primary text-ion-primary hover:bg-ion-primary/10',
			secondary: 'border border-ion-secondary text-ion-secondary hover:bg-ion-secondary/10',
			danger: 'border border-ion-danger text-ion-danger hover:bg-ion-danger/10',
			medium: 'border border-ion-medium text-ion-medium hover:bg-ion-medium/10',
			dark: 'border border-ion-dark text-ion-dark hover:bg-ion-dark/10'
		}
	};
</script>

<!-- A button, or a link when given an href. -->
<Button.Root
	class="gaia-font inline-flex shrink-0 cursor-pointer items-center justify-center gap-2 text-sm tracking-wide no-underline transition-colors disabled:cursor-default disabled:opacity-50 {fill ===
	'solid'
		? 'shadow-md'
		: ''} {icon ? 'size-12 rounded-full p-0' : 'min-h-9 rounded px-4'} {colors[fill][color]} {expand ? 'flex w-full' : ''} {className}"
	{...rest}
>
	{@render children?.()}
</Button.Root>
