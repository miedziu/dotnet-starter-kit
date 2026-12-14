using System.Text;
using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Chats;

namespace FSH.Modules.Civic.Features.v1.Chats.PostChatMessage;

public sealed class PostChatMessageCommandValidator : AbstractValidator<PostChatMessageCommand>
{
    public PostChatMessageCommandValidator()
    {
        RuleFor(x => x.Kind).NotEmpty().Must(CivicChatRoomResolver.Kinds.Contains)
            .WithMessage("Nieznany rodzaj pokoju czatu.");
        RuleFor(x => x.Id).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Text)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .MaximumLength(255)
            .Must(text => Encoding.UTF8.GetByteCount(text) <= 255)
            .WithMessage("Wiadomość może mieć maksymalnie 255 bajtów.")
            .Must(text => !text.Contains('\r', StringComparison.Ordinal) && !text.Contains('\n', StringComparison.Ordinal))
            .WithMessage("Wiadomość musi mieścić się w jednej linii.");
    }
}
