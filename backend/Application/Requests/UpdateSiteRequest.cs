namespace Application.Requests;

public record UpdateSiteRequest(
    string Name,
    string Url,
    string Description,
    string ApiToken
);
