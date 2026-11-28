import type { Identifier } from '#lib/utils/miscellanea.js';
import type { ActiveView, InteractiveElementState, InteractiveElementType } from '#lib/utils/types.js';

export const CommonWorkflowStates = {
	ABORT: -100,
	RESET: -42,
	CANCEL: -1,
	PERFORM_ACTION: 42,
	PERFORM_CONVERSION: 43
};

/** A button of the status bar (or of a dialog): the state it leads to, and what it carries. */
export interface Command {
	nextState: number;
	text?: string;
	isPrimary?: boolean;
	data?: any;
}

export const CommonCommands = {
	Confirm: {
		text: 'Confirm',
		nextState: CommonWorkflowStates.PERFORM_ACTION,
		isPrimary: true
	},
	Cancel: {
		text: 'Cancel',
		nextState: CommonWorkflowStates.CANCEL,
		isPrimary: false
	},
	Abort: {
		text: 'Abort',
		nextState: CommonWorkflowStates.ABORT,
		isPrimary: false
	},
	Reset: {
		text: 'Reset',
		nextState: CommonWorkflowStates.RESET,
		isPrimary: false
	}
};

/** A board element the move being built makes clickable or shows as selected (a workflow's state lists them). */
export interface InteractiveElement {
	id?: Identifier;
	type: InteractiveElementType;
	state: InteractiveElementState;
	notes?: string;
}

/** A step of a move being built: what the status bar says, its buttons, the clickable elements, the view it shows. */
export interface WorkflowState {
	id: number;
	message: string;
	commands?: Command[];
	interactiveElements?: InteractiveElement[];
	view?: ActiveView;
	data?: any;
}
