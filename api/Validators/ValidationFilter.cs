
using FluentValidation;
using ListingsApi.Contracts;

namespace ListingsApi.Validators;

public class ValidationFilter<T>(IValidator<T> validator) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext ctx,
        EndpointFilterDelegate next)
    {
        var request = ctx.Arguments.OfType<T>().FirstOrDefault();

        if (request is null)
        {
            return TypedResults.Problem(
                "Пустое тело запроса",
                statusCode: 400
            );
        }

        var validationContext = new ValidationContext<T>(request);

        if (request is UpdateListingRequest)
        {
            var id = ctx.Arguments.OfType<int>().FirstOrDefault();
            validationContext.RootContextData["ListingId"] = id;
        }

        var result = await validator.ValidateAsync(
            validationContext,
            ctx.HttpContext.RequestAborted
        );

        if (!result.IsValid)
        {
            return TypedResults.ValidationProblem(result.ToDictionary());
        }

        return await next(ctx);
    }
}
