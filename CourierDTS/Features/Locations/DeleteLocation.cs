using MediatR;
using SqlKata.Execution;

namespace CourierDTS.Features.Locations
{
    public record DeleteLocationCommand(int Id) : IRequest<bool>;

    public class DeleteLocationHandler : IRequestHandler<DeleteLocationCommand, bool>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<DeleteLocationHandler> _logger;

        public DeleteLocationHandler(QueryFactory db, ILogger<DeleteLocationHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<bool> Handle(DeleteLocationCommand request, CancellationToken cancellationToken)
        {
            var affected = await _db.Query("Locations").Where("Id", request.Id).DeleteAsync(cancellationToken: cancellationToken);
            if (affected == 0)
                return false;

            _logger.LogInformation("Location {LocationId} deleted", request.Id);

            return true;
        }
    }
}
