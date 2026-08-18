using MediatR;
using SqlKata.Execution;
using CourierDTS.Common;
using CourierDTS.Models;

namespace CourierDTS.Features.Journeys
{
    public enum CancelJourneyOutcome
    {
        NotFound,
        AlreadyFinished,
        Cancelled
    }

    // "Yolculuğu iptal et" butonu ("emin misin?" onayından sonra) - kurye üzerindeki
    // materyallere hiç dokunmuyor (zaten Delivered/Cancelled/Damaged/Lost dışındakiler
    // olduğu sürece admin/kurye bunları başka bir sefere devredebilir), sadece seferi kapatır.
    // Notes opsiyonel: kuryenin iptal sebebi olarak yazdığı serbest metin.
    public record CancelJourneyCommand(int JourneyId, string? Notes) : IRequest<CancelJourneyOutcome>;

    public class CancelJourneyHandler : IRequestHandler<CancelJourneyCommand, CancelJourneyOutcome>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<CancelJourneyHandler> _logger;

        public CancelJourneyHandler(QueryFactory db, ILogger<CancelJourneyHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<CancelJourneyOutcome> Handle(CancelJourneyCommand request, CancellationToken cancellationToken)
        {
            var journey = await _db.Query("Courier_Tours").Where("Id", request.JourneyId).FirstOrDefaultAsync<Courier_Tour>(cancellationToken: cancellationToken);
            if (journey == null)
                return CancelJourneyOutcome.NotFound;

            if (journey.Status != JourneyStatus.InProgress)
                return CancelJourneyOutcome.AlreadyFinished;

            // İptalde de kullanılan yolun uzunluğu hesaplanıp yazılıyor, ama sapma
            // yüzdesi hesaplanmıyor - yolculuk düzgün tamamlanmadığı için "planlanana
            // göre sapma" anlamlı bir metrik değil.
            var route = await JourneyDistanceCalculator.ComputeAsync(_db, request.JourneyId, cancellationToken);

            await _db.Query("Courier_Tours").Where("Id", request.JourneyId).UpdateAsync(new
            {
                Status = (int)JourneyStatus.Cancelled,
                EndTime = TurkeyTime.Now,
                ActualDistanceMeters = route.ActualDistanceMeters,
                ArrivalLatitude = route.LastLatitude,
                ArrivalLongitude = route.LastLongitude,
                CancelNotes = request.Notes
            }, cancellationToken: cancellationToken);

            _logger.LogInformation("Journey {JourneyId} cancelled (actual {ActualDistance}m)", request.JourneyId, route.ActualDistanceMeters);

            return CancelJourneyOutcome.Cancelled;
        }
    }
}
