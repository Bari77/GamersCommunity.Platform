export type SuccessKind = "created" | "saved" | "deleted" | "done";

/** RPC that only read, or that the page sends on its own. */
const SILENT_ACTIONS = /^(count|dashboard|get|list|load|markread|options|resolve|search|staffget|stafflist|touch)/;

/** Changes the screen already answers for: `resource/action`, in lower case. */
const VISIBLE_CHANGES = [
    // Chats: the message or the conversation shows up at once.
    /^messages\//,
    /^conversations\/create$/,
    /^lfgads\/(create|delete)$/,
    // Walls: the post shows up, or a notice says it awaits a review.
    /^gameposts\/create$/,
    // The form gives way to "waiting for a decision", the button to "Friend request sent".
    /applications\/create$/,
    /^friends\/create$/,
    // The bell, a switch, an answer button and a list order show their own state.
    /^notifications\//,
    /^notificationpreferences\//,
    /^eventsusersinterests\//,
    /\/reorder$/,
    // The form gives way to a receipt, the terms close and the site opens.
    /^reports\/submit$/,
    /^users\/acceptterms$/,
];

const METHOD_ACTIONS: Record<string, string> = { POST: "create", PUT: "update", PATCH: "update", DELETE: "delete" };

/**
 * Tells which confirmation a successful Gateway call deserves, or null when it changed nothing or when
 * the screen already shows the outcome. An unknown action is confirmed: a new feature is never silent.
 *
 * @param path Path under the API root: `/service/resource[/id][/actions/Action]`.
 */
export function successKindOf(method: string, path: string): SuccessKind | null {
    const [service, resource, ...rest] = path.toLowerCase().split("?")[0].split("/").filter(Boolean);
    if (!resource || service === "auth") {
        return null;
    }

    const rpc = rest.at(-2) === "actions" ? rest.at(-1) : undefined;
    const action = rpc ?? METHOD_ACTIONS[method];

    // Loading a player creates their sheet in a game, always on their request.
    if (resource === "players" && rpc === "load") {
        return "created";
    }
    if (
        !action ||
        (rpc && SILENT_ACTIONS.test(rpc)) ||
        VISIBLE_CHANGES.some((change) => change.test(`${resource}/${action}`))
    ) {
        return null;
    }

    if (action === "create") {
        return "created";
    }
    if (action === "delete" || action === "disband") {
        return "deleted";
    }
    return /^(set|update)/.test(action) ? "saved" : "done";
}
