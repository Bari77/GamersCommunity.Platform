import { AppNotification } from "../models/notification.model";

export interface NotificationPayload {
    peerId?: number;
    peerNickname?: string;
    peerDiscriminator?: string;
    preview?: string;
    friendshipPublicId?: string;
    messagePublicId?: string;
    kind?: string;
    entitled?: string;
    endDate?: string;
    /** Slug of the game that sent the notification. */
    game?: string;
    gameTitle?: string;
    /** Texts written by the game, by language code (`en` always present). */
    title?: Record<string, string>;
    body?: Record<string, string> | null;
}

/** Text in the reader's language, or English. */
export function pickLocalized(texts: Record<string, string> | null | undefined, locale: string): string | null {
    if (!texts) {
        return null;
    }
    return texts[locale.split("-")[0]] ?? texts["en"] ?? null;
}

export function parseNotificationPayload(payloadJson: string | null): NotificationPayload {
    if (!payloadJson) {
        return {};
    }
    try {
        return JSON.parse(payloadJson) as NotificationPayload;
    } catch {
        return {};
    }
}

export function notificationPeerLabel(payload: NotificationPayload): string {
    const nick = payload.peerNickname?.trim();
    if (!nick) {
        return payload.peerId ? `#${payload.peerId}` : "";
    }
    const disc = payload.peerDiscriminator?.trim();
    return disc ? `${nick}#${disc}` : nick;
}

export function localizeNotificationTitle(item: AppNotification, locale = "en"): string {
    if (item.idGame !== null) {
        return pickLocalized(parseNotificationPayload(item.payloadJson).title, locale) ?? item.title;
    }
    switch (item.title) {
        case "notifications.friendRequest.title":
            return $localize`:@@notifications.friendRequest.title:Friend request`;
        case "notifications.friendAccepted.title":
            return $localize`:@@notifications.friendAccepted.title:Friend request accepted`;
        case "notifications.sanction.mute.title":
            return $localize`:@@notifications.sanction.mute.title:You were muted`;
        default:
            return item.title;
    }
}

/** Name of the game that sent the notification, or null for the platform's own. */
export function notificationSourceLabel(item: AppNotification): string | null {
    if (item.idGame === null) {
        return null;
    }
    const payload = parseNotificationPayload(item.payloadJson);
    return payload.gameTitle?.trim() || payload.game || null;
}

export function localizeNotificationBody(item: AppNotification, locale = "en"): string | null {
    if (!item.body) {
        return null;
    }

    const payload = parseNotificationPayload(item.payloadJson);
    if (item.idGame !== null) {
        return pickLocalized(payload.body, locale) ?? item.body;
    }
    const name = notificationPeerLabel(payload);

    switch (item.body) {
        case "notifications.friendRequest.body":
            return $localize`:@@notifications.friendRequest.body:${name}:name: wants to add you`;
        case "notifications.friendAccepted.body":
            return $localize`:@@notifications.friendAccepted.body:${name}:name: accepted your request`;
        case "notifications.sanction.mute.body": {
            const reason = payload.entitled?.trim() || item.body;
            return $localize`:@@notifications.sanction.mute.body:A moderator muted you: ${reason}:reason:`;
        }
        default:
            return item.body;
    }
}
