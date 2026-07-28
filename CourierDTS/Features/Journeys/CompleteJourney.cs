using MediatR;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Journeys
{
    public enum CompleteJourneyOutcome
    {
        NotFound,
        AlreadyFinished,
        HasUndeliveredMaterials,
        Completed
    }

    // Kurye hedefe yaklaştığında mobil app'te çıkan "Bitir" butonuna basınca
    // çağrılır - sefer o an tamamlanmış sayılır. (Hedefe yaklaşma tespiti client
    // tarafında, kuryenin kendi GPS konumu ile EndLocation koordinatı
    // karşılaştırılarak yapılıyor; bu endpoint sadece butona basılınca tetiklenir.)
    public record CompleteJourneyCommand(int JourneyId) : IRequest<CompleteJourneyOutcome>;

    public class CompleteJourneyHandler : IRequestHandler<CompleteJourneyCommand, CompleteJourneyOutcome>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<CompleteJourneyHandler> _logger;

        public CompleteJourneyHandler(QueryFactory db, ILogger<CompleteJourneyHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<CompleteJourneyOutcome> Handle(CompleteJourneyCommand request, CancellationToken cancellationToken)
        {
            var journey = await _db.Query("Courier_Tours").Where("Id", request.JourneyId).FirstOrDefaultAsync<Courier_Tour>(cancellationToken: cancellationToken);
            if (journey == null)
                return CompleteJourneyOutcome.NotFound;

            if (journey.Status != JourneyStatus.InProgress)
                return CompleteJourneyOutcome.AlreadyFinished;

            // "Kuryenin üzerinde henüz teslim edilmemiş materyal varken seferi
            // sonlandırması sistem tarafından engellenecektir" - bu sefere bağlı
            // (JourneyId) hiçbir Material, sonuçlanmış (Delivered/Cancelled/
            // Damaged/Lost) dışında bir durumda olmamalı.
            var hasUndelivered = await _db.Query("Materials")
                .Where("JourneyId", request.JourneyId)
                .Where("Status", "<>", (int)PackageStatus.Delivered)
                .Where("Status", "<>", (int)PackageStatus.Cancelled)
                .Where("Status", "<>", (int)PackageStatus.Damaged)
                .Where("Status", "<>", (int)PackageStatus.Lost)
                .FirstOrDefaultAsync<Material>(cancellationToken: cancellationToken) != null;

            if (hasUndelivered)
                return CompleteJourneyOutcome.HasUndeliveredMaterials;

            await _db.Query("Courier_Tours").Where("Id", request.JourneyId).UpdateAsync(new
            {
                Status = (int)JourneyStatus.Completed,
                EndTime = DateTime.UtcNow
            }, cancellationToken: cancellationToken);

            _logger.LogInformation("Journey {JourneyId} completed", request.JourneyId);

            return CompleteJourneyOutcome.Completed;
        }
    }
}
