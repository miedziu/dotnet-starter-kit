using System.Text;
using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Chats;

namespace FSH.Modules.Civic.Features.v1.Chats.PostChatMessage;

public sealed class PostChatMessageCommandValidator : AbstractValidator<PostChatMessageCommand>
{
    public PostChatMessageCommandValidator()
    {
        RuleFor(x => x.Kind).NotEmpty().Must(CivicChatRoomResolver.Kinds.Contains)
            .WithMessage("Unknown chat room kind.");
        RuleFor(x => x.Id).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Text)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .MaximumLength(255)
            .Must(text => Encoding.UTF8.GetByteCount(text) <= 255)
            .WithMessage("A message may be at most 255 bytes.")
            .Must(text => !text.Contains('\r', StringComparison.Ordinal) && !text.Contains('\n', StringComparison.Ordinal))
            .WithMessage("A message must fit on one line.");
    }
}
