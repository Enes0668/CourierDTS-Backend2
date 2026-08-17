# Xcode / Mac'ten GPS Telemetri Testi

Amaç: iOS tarafından (Xcode, gerçek cihaz veya simülatör) backend'e GPS noktası
göndermek ve `GPS_Logs` tablosuna gerçekten kayıt düştüğünü doğrulamak.

Backend'de bunun için hazır bir uçtan uca akış var; tek bir "GPS gönder" endpoint'i
yeterli değil, sırasıyla 3 çağrı gerekiyor: **login → sefer başlat → telemetri gönder**.
Sebebi: telemetri endpoint'i, sadece o kuryenin **aktif (InProgress) bir seferi varsa**
kayıt yazıyor; aktif sefer yoksa istek `200 OK` döner ama arkada hiçbir satır eklenmez
(bkz. [TelemetryBatch.cs:32-37](../CourierDTS/Features/Telemetry/TelemetryBatch.cs#L32)).
Test ederken en çok kafa karıştıran nokta burası.

---

## 0) Ön koşullar

- Backend'in adresi (`BASE_URL`) - yerelde `http://localhost:5267` ya da Docker/Render adresi.
- Sistemde bir **kurye** kullanıcısı olmalı (admin panelinden `POST /api/couriers` ile
  oluşturulmuş olabilir, ya da mevcut bir kurye kullanılabilir).
- En az bir **Location** kaydı olmalı (`GET /api/locations`) - sefer başlatırken
  `endLocationId` gerçek bir kayda işaret etmeli.
- **HTTP (https değil) kullanıyorsan** Xcode projesinin `Info.plist`'inde App
  Transport Security (ATS) için o host'a istisna eklenmeli, yoksa istek Xcode
  tarafında backend'e hiç ulaşmadan sessizce başarısız olur:

  ```xml
  <key>NSAppTransportSecurity</key>
  <dict>
      <key>NSExceptionDomains</key>
      <dict>
          <key>localhost</key>
          <dict>
              <key>NSExceptionAllowsInsecureHTTPLoads</key>
              <true/>
          </dict>
      </dict>
  </dict>
  ```

- CORS burada bir engel değil - CORS sadece tarayıcı isteklerini etkiler, native
  `URLSession` çağrılarını etkilemez.

---

## 1) Swift tarafı - istek/cevap modelleri

```swift
import Foundation
import CoreLocation

let BASE_URL = URL(string: "http://localhost:5267")!

// MARK: - Login

struct LoginRequest: Codable {
    let username: String
    let password: String
}

struct LoginResponse: Codable {
    let userId: Int
    let username: String
    let fullName: String
    let role: String
    let token: String
}

// MARK: - Journey start

struct PlannedPathPoint: Codable {
    let lat: Double
    let lng: Double
}

struct StartJourneyRequest: Codable {
    let courierId: Int
    let startLocationId: Int?
    let endLocationId: Int
    let materialIds: [Int]
    let plannedPath: [PlannedPathPoint]
    let plannedDistanceMeters: Double
}

struct StartJourneyResponse: Codable {
    let journeyId: Int
}

// MARK: - Telemetry batch

struct TelemetryPoint: Codable {
    let lat: Double
    let lng: Double
    let timestamp: String   // ISO 8601, örn. "2026-08-12T12:00:01Z"
    let isFromMockProvider: Bool
}

struct TelemetryContext: Codable {
    let courierId: Int
    let journeyId: Int

    enum CodingKeys: String, CodingKey {
        case courierId = "courier_id"
        case journeyId = "journey_id"
    }
}

struct TelemetryPayload: Codable {
    let actualPathSegment: [TelemetryPoint]

    enum CodingKeys: String, CodingKey {
        case actualPathSegment = "actual_path_segment"
    }
}

struct TelemetryBatchRequest: Codable {
    let eventName: String
    let timestamp: String
    let context: TelemetryContext
    let payload: TelemetryPayload

    enum CodingKeys: String, CodingKey {
        case eventName = "event_name"
        case timestamp, context, payload
    }
}

struct TelemetryBatchResponse: Codable {
    let storedCount: Int
    let isArrived: Bool
    let distanceMeters: Double?
}
```

## 2) İstekleri atan servis

```swift
enum ApiError: Error { case httpError(Int, String) }

final class CourierApi {
    var token: String?

    private func request<T: Decodable>(
        _ path: String,
        method: String,
        body: (any Encodable)? = nil
    ) async throws -> T {
        var req = URLRequest(url: BASE_URL.appendingPathComponent(path))
        req.httpMethod = method
        req.setValue("application/json", forHTTPHeaderField: "Content-Type")
        if let token { req.setValue("Bearer \(token)", forHTTPHeaderField: "Authorization") }
        if let body { req.httpBody = try JSONEncoder().encode(body) }

        let (data, response) = try await URLSession.shared.data(for: req)
        guard let http = response as? HTTPURLResponse, (200...299).contains(http.statusCode) else {
            let status = (response as? HTTPURLResponse)?.statusCode ?? -1
            throw ApiError.httpError(status, String(data: data, encoding: .utf8) ?? "")
        }
        return try JSONDecoder().decode(T.self, from: data)
    }

    // 1) Kurye olarak giriş yap, token'ı sakla
    func login(username: String, password: String) async throws -> LoginResponse {
        let result: LoginResponse = try await request(
            "api/login", method: "POST", body: LoginRequest(username: username, password: password))
        self.token = result.token
        return result
    }

    // 2) Aktif sefer başlat - telemetri kaydı için ön koşul
    func startJourney(courierId: Int, endLocationId: Int) async throws -> Int {
        let body = StartJourneyRequest(
            courierId: courierId,
            startLocationId: nil,
            endLocationId: endLocationId,
            materialIds: [],
            plannedPath: [PlannedPathPoint(lat: 41.015, lng: 28.979)],
            plannedDistanceMeters: 100
        )
        let result: StartJourneyResponse = try await request("api/journeys/start", method: "POST", body: body)
        return result.journeyId
    }

    // 3) Tek bir GPS noktasını (ör. CLLocationManager'dan gelen) gönder
    func sendGpsPoint(courierId: Int, journeyId: Int, location: CLLocation) async throws -> TelemetryBatchResponse {
        let iso = ISO8601DateFormatter().string(from: location.timestamp)
        let point = TelemetryPoint(
            lat: location.coordinate.latitude,
            lng: location.coordinate.longitude,
            timestamp: iso,
            isFromMockProvider: false
        )
        let body = TelemetryBatchRequest(
            eventName: "gps_batch",
            timestamp: ISO8601DateFormatter().string(from: Date()),
            context: TelemetryContext(courierId: courierId, journeyId: journeyId),
            payload: TelemetryPayload(actualPathSegment: [point])
        )
        return try await request("api/telemetry/batch", method: "POST", body: body)
    }
}
```

## 3) Kullanımı (örn. bir test view'ında ya da command-line aracında)

```swift
Task {
    let api = CourierApi()
    do {
        let login = try await api.login(username: "kurye1", password: "sifre")
        print("Giriş OK, rol:", login.role)

        let journeyId = try await api.startJourney(courierId: login.userId, endLocationId: 1)
        print("Sefer başladı, journeyId:", journeyId)

        // Gerçek cihazda CLLocationManager'dan gelen CLLocation kullan;
        // burada elle bir nokta örneği:
        let fakeLocation = CLLocation(latitude: 41.015, longitude: 28.979)
        let result = try await api.sendGpsPoint(courierId: login.userId, journeyId: journeyId, location: fakeLocation)

        print("storedCount:", result.storedCount)   // 0'dan büyükse kayıt gerçekten oluştu
    } catch {
        print("Hata:", error)
    }
}
```

`CLLocationManager` ile canlı konum akışı kullanacaksanız `didUpdateLocations`
delegate metodunda gelen her `CLLocation` için `sendGpsPoint` çağırmak yeterli
(ya da birkaçını biriktirip `actualPathSegment` içinde toplu göndermek - endpoint
zaten bir liste kabul ediyor, adı da "batch").

---

## 4) Kaydın gerçekten düştüğünü doğrulama

**A) `storedCount` üzerinden (en hızlısı):** `sendGpsPoint` çağrısının cevabındaki
`storedCount` alanı gönderilen nokta sayısı kadar geldiyse kayıt olmuştur. `0` ise
ya sefer `InProgress` değildir ya da `actualPathSegment` boş gönderilmiştir.

**B) Admin token'ıyla API'den okuma:**
```bash
curl -X POST "http://localhost:5267/api/telemetry" \
  -H "Authorization: Bearer <admin_token>" \
  -H "Content-Type: application/json" \
  -d '{"journeyId": <journeyId>}'
```
O seferin tüm GPS noktalarını zaman sırasıyla döner
([GetTelemetry.cs](../CourierDTS/Features/Telemetry/GetTelemetry.cs)). Not: bu endpoint
artık `POST` - `journeyId` gibi kimlikler URL'de/access log'larda düz metin
kalmasın diye body'ye taşındı.

**C) Doğrudan veritabanından:**
```sql
SELECT * FROM "GPS_Logs" WHERE "JourneyId" = <journeyId> ORDER BY "Timestamp";
```

---

## Sık karşılaşılan hatalar

| Belirti | Sebep |
|---|---|
| `storedCount: 0` ama istek `200 OK` | Sefer `InProgress` değil - önce `journeys/start` çağrılmamış ya da sefer zaten bitmiş/iptal edilmiş |
| `401 Unauthorized` | Token eksik/yanlış, ya da `Authorization: Bearer <token>` header'ı doğru formatta değil |
| `journeys/start` `400 Bad Request` döner | Kuryenin zaten aktif bir seferi var - önce onu bitirin (`PUT /api/journeys/{id}/complete`) ya da iptal edin (`cancel`) |
| İstek Xcode'da hiç network log'una düşmüyor | ATS - `Info.plist`'e HTTP istisnası eklenmemiş (bkz. Ön koşullar) |
| FK constraint hatası (`endLocationId`) | Verilen id, `Locations` tablosunda yok - önce `GET /api/locations` ile gerçek bir id alın |
