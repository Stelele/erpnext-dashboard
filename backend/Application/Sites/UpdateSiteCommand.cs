using Application.Abstractions;
using Application.Caching;
using FluentValidation;

namespace Application.Sites;

[InvalidateCache(Category = "sites")]
public record UpdateSiteCommand(
    Guid Id,
    string Name,
    string Url,
    string Description,
    string ApiToken
) : ICommand;

public class UpdateSiteCommandValidator : AbstractValidator<UpdateSiteCommand>
{
    public UpdateSiteCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Url)
            .NotEmpty()
            .Must(BeAValidUrl)
            .WithMessage("The URL must be a valid absolute URL.");

        RuleFor(x => x.Description)
            .MaximumLength(1000);
    }

    private bool BeAValidUrl(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uriResult)
               && uriResult.Scheme == Uri.UriSchemeHttps;
    }
}
