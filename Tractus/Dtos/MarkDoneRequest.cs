namespace Tractus.Dtos;

/* Inbound shape for PATCH /Session/{sessionId}/entries/{entryId}/done. Deliberately no
 * [Required] on Done — [Required] on a non-nullable bool checks "not equal to the
 * default value," and the default value is false. That would make {"done": false} look
 * indistinguishable from "the field wasn't sent at all," rejecting exactly the value
 * this endpoint needs to accept most often (un-marking an entry as done). */
public record MarkDoneRequest(bool Done);
