export type ServicePartKind = "api" | "consumer" | "front";

/** One image of a microservice. Version null: unknown (not built from a tag, or not answering). */
export interface ServicePart {
    kind: ServicePartKind;
    version: string | null;
}
