import { ConversationDto } from "../dto/conversation.dto";
import { MessageDto } from "../dto/message.dto";
import { Conversation } from "./conversation.model";
import { DirectMessage } from "./message.model";

describe("Conversations with a deleted account", () => {
    const dto: ConversationDto = {
        publicId: "c-1",
        kind: "dm",
        displayTitle: "",
        isOwner: false,
        creationDate: "2026-12-24T10:00:00Z",
        peerId: 7,
        peerPublicId: "u-7",
        peerNickname: "",
    };

    it("keeps a title and knows the peer is gone", () => {
        const conversation = Conversation.fromDto(dto);

        expect(conversation.displayTitle).toBe("Deleted account");
        expect(conversation.isPeerDeleted).toBeTrue();
        expect(Conversation.fromDto({ ...dto, peerNickname: "Sam" }).isPeerDeleted).toBeFalse();
        expect(Conversation.fromDto({ ...dto, kind: "group" }).isPeerDeleted).toBeFalse();
    });

    it("signs the messages without a link to a profile", () => {
        const message = DirectMessage.fromDto({
            publicId: "m-1",
            content: "Farewell",
            idSender: 7,
            senderPublicId: "u-7",
            senderNickname: "",
            creationDate: "2026-12-24T10:00:00Z",
        } as MessageDto);

        expect(message.senderNickname).toBe("Deleted account");
        expect(message.senderPublicId).toBe("");
    });
});
