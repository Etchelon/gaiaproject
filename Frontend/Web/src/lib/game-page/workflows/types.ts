import type { Identifier } from '#lib/utils/miscellanea.js';
import type { InteractiveElementState, InteractiveElementType } from '#lib/utils/types.js';

/** A board element the move being built makes clickable or shows as selected (a workflow's state lists them). */
export interface InteractiveElement {
	id?: Identifier;
	type: InteractiveElementType;
	state: InteractiveElementState;
	notes?: string;
}
