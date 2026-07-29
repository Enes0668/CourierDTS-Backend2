using MediatR;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Admins
{
    public record GetAdminsQuery : IRequest<IEnumerable<AdminSummaryDto>>;

    public class GetAdminsHandler : IRequestHandler<GetAdminsQuery, IEnumerable<AdminSummaryDto>>
    {
        private readonly QueryFactory _db;

        public GetAdminsHandler(QueryFactory db)
        {
            _db = db;
        }

        public async Task<IEnumerable<AdminSummaryDto>> Handle(GetAdminsQuery request, CancellationToken cancellationToken)
        {
            var admins = await _db.Query("Users")
                .Where("Role", (int)UserRole.Admin)
                .GetAsync<User>(cancellationToken: cancellationToken);

            return admins.Select(a => new AdminSummaryDto(a.Id, a.Username, a.FullName, a.Phone));
        }
    }
}
