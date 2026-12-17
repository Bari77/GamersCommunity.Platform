export interface NotificationDto {
    id: number;
    publicId: string;
    idUser: number;
    /** Game that sent the notification; absent for the platform's own. */
    idGame?: number | null;
    kind: string;
    title: string;
    body?: string | null;
    linkUrl?: string | null;
    isRead: boolean;
    payloadJson?: string | null;
    creationDate: string;
}
