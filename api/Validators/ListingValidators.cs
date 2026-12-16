using FluentValidation;
using ListingsApi.Contracts;
using ListingsApi.Data;
using Microsoft.EntityFrameworkCore;

namespace ListingsApi.Validators;

public abstract class ListingFieldsValidator<T> : AbstractValidator<T>
    where T : IListingFields
{
    protected ListingFieldsValidator(AppDbContext db)
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .WithMessage("Укажите заголовок")
            .MinimumLength(5)
            .WithMessage("Не короче 5 символов")
            .MaximumLength(200)
            .WithMessage("Не длиннее 200 символов")
            .MustAsync(async (request, title, context, ct) =>
            {
                if (string.IsNullOrWhiteSpace(title))
                    return true;

                var currentId = 0;

                if (context.RootContextData.TryGetValue(
                    "ListingId", out var value) && value is int existingId)
                {
                    currentId = existingId;
                }

                var normalizedTitle = title.Trim();

                var titlesInDistrict = await db.Listings
                    .Where(l => l.DistrictId == request.DistrictId && l.Id != currentId)
                    .Select(l => l.Title)
                    .ToListAsync(ct);

                return !titlesInDistrict.Any(t =>
                    string.Equals(t.Trim(), normalizedTitle, StringComparison.OrdinalIgnoreCase));
            })
            .WithMessage(
                "В этом районе уже есть объявление с таким заголовком"
            );

        RuleFor(x => x.Price)
            .GreaterThan(0)
            .WithMessage("Цена больше 0")
            .LessThanOrEqualTo(1_000_000_000)
            .WithMessage("Слишком большая цена");

        RuleFor(x => x.Rooms)
            .InclusiveBetween(1, 10)
            .WithMessage("Комнат — от 1 до 10");

        RuleFor(x => x.Address)
            .MaximumLength(300)
            .WithMessage("Не длиннее 300 символов");

        RuleFor(x => x.DistrictId)
            .MustAsync((id, ct) =>
                db.Districts.AnyAsync(d => d.Id == id, ct))
            .WithMessage("Район не найден");
    }
}

public class CreateListingRequestValidator(AppDbContext db)
    : ListingFieldsValidator<CreateListingRequest>(db);

public class UpdateListingRequestValidator(AppDbContext db)
    : ListingFieldsValidator<UpdateListingRequest>(db);
