-- CourierDTS schema (Dapper + SqlKata veri erişimi için elle yönetilen DDL).
-- EF Core migration'larının yerini alıyor; her CREATE/ALTER idempotent olacak
-- şekilde yazıldı ki uygulama her başlangıçta güvenle çalıştırabilsin.

-- ---------------------------------------------------------------------------
-- Eski tablo adlarından model sınıflarıyla eşleşen yeni adlara geçiş
-- (Packages -> Materials, PackageHistories -> Material_Logs, Journeys ->
-- Courier_Tours, TelemetryLogs -> GPS_Logs). Bu blok EN BAŞTA çalışmalı -
-- aşağıdaki CREATE TABLE IF NOT EXISTS'ler yeni adlarla yazıldığı için, rename
-- burada yapılmazsa CREATE TABLE boş bir tablo yaratıp asıl veriyi (eski adlı
-- tabloda) yetim bırakır. Sadece eski ad varken ve yeni ad henüz yokken
-- çalışır - veri kaybı olmadan taşır, idempotent.
-- ---------------------------------------------------------------------------
DO $$
BEGIN
    IF to_regclass('"Packages"') IS NOT NULL AND to_regclass('"Materials"') IS NULL THEN
        ALTER TABLE "Packages" RENAME TO "Materials";
    END IF;

    IF to_regclass('"PackageHistories"') IS NOT NULL AND to_regclass('"Material_Logs"') IS NULL THEN
        ALTER TABLE "PackageHistories" RENAME TO "Material_Logs";
    END IF;

    IF to_regclass('"Journeys"') IS NOT NULL AND to_regclass('"Courier_Tours"') IS NULL THEN
        ALTER TABLE "Journeys" RENAME TO "Courier_Tours";
    END IF;

    IF to_regclass('"TelemetryLogs"') IS NOT NULL AND to_regclass('"GPS_Logs"') IS NULL THEN
        ALTER TABLE "TelemetryLogs" RENAME TO "GPS_Logs";
    END IF;
END $$;

CREATE TABLE IF NOT EXISTS "Locations" (
    "Id" SERIAL PRIMARY KEY,
    "Name" TEXT NOT NULL,
    "Address" TEXT NOT NULL DEFAULT '',
    "Latitude" DOUBLE PRECISION NOT NULL,
    "Longitude" DOUBLE PRECISION NOT NULL,
    "ContactPerson" TEXT NOT NULL,
    "ContactPhone" TEXT NOT NULL,
    "CreatedAt" TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- Var olan kurulumlarda tablo Address olmadan yaratılmış olabilir - DEFAULT ''
-- sayesinde var olan satırlar boş adresle devam eder, yeni kayıtlar dolu gelir.
ALTER TABLE "Locations" ADD COLUMN IF NOT EXISTS "Address" TEXT NOT NULL DEFAULT '';
ALTER TABLE "Locations" ADD COLUMN IF NOT EXISTS "CreatedAt" TIMESTAMPTZ NOT NULL DEFAULT NOW();

-- Users - Admin ve Courier'in birleştiği tek tablo (Role: 0=Admin, 1=Courier).
-- Username: giriş kimliği. FullName: kişinin tam adı (Name/Surname diye ayrı
-- tutulmuyor). Sex/DateOfBirth/IsActive/LastLat/LastLng/ActiveVehicleId sadece
-- Role=Courier satırlarında doldurulur, Admin satırlarında null/varsayılan kalır.
CREATE TABLE IF NOT EXISTS "Users" (
    "Id" SERIAL PRIMARY KEY,
    "Role" INTEGER NOT NULL,
    "Username" TEXT NOT NULL,
    "FullName" TEXT NOT NULL DEFAULT '',
    "Sex" CHAR(1) NULL,
    "DateOfBirth" DATE NULL,
    "Phone" TEXT NOT NULL,
    "PasswordHash" TEXT NOT NULL DEFAULT '',
    "IsActive" BOOLEAN NULL,
    "LastLat" DOUBLE PRECISION NULL,
    "LastLng" DOUBLE PRECISION NULL,
    "ActiveVehicleId" INTEGER NULL,
    "CreatedAt" TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- Var olan kurulumlarda tablo hâlâ eski Name/Surname kolonlarıyla yaratılmış
-- olabilir (bu şemanın önceki bir sürümünden) - Name -> Username olarak yeniden
-- adlandırılır (login kimliği aynı kalır), Surname FullName'e katılır, sonra
-- Surname düşürülür. "Username" zaten varsa (taze kurulum ya da daha önce
-- taşınmış) tamamen no-op.
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'Users' AND column_name = 'Name')
       AND NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'Users' AND column_name = 'Username') THEN

        ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "FullName" TEXT;

        UPDATE "Users"
        SET "FullName" = TRIM(BOTH ' ' FROM CONCAT("Name", CASE WHEN "Surname" IS NOT NULL AND "Surname" <> '' THEN ' ' || "Surname" ELSE '' END))
        WHERE "FullName" IS NULL;

        ALTER TABLE "Users" RENAME COLUMN "Name" TO "Username";
        ALTER TABLE "Users" ALTER COLUMN "FullName" SET NOT NULL;
        ALTER TABLE "Users" ALTER COLUMN "FullName" SET DEFAULT '';

        IF EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'Users' AND column_name = 'Surname') THEN
            ALTER TABLE "Users" DROP COLUMN "Surname";
        END IF;
    END IF;
END $$;

-- Var olan kurulumlarda IsActive NOT NULL DEFAULT FALSE olarak yaratılmış olabilir -
-- Admin için "aktif/pasif" kavramı yok, false yazmak yanlış bir anlam taşırdı;
-- artık null = "bu kullanıcı için anlamsız" demek. DROP NOT NULL/DEFAULT zaten
-- nullable/default'suz bir kolonda no-op, tekrar çalıştırmak güvenli.
ALTER TABLE "Users" ALTER COLUMN "IsActive" DROP NOT NULL;
ALTER TABLE "Users" ALTER COLUMN "IsActive" DROP DEFAULT;
ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "CreatedAt" TIMESTAMPTZ NOT NULL DEFAULT NOW();

CREATE TABLE IF NOT EXISTS "Vehicles" (
    "Id" SERIAL PRIMARY KEY,
    "PlateNumber" TEXT NOT NULL,
    "VehicleType" TEXT NOT NULL,
    "CourierId" INTEGER NULL,
    "CreatedAt" TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

ALTER TABLE "Vehicles" ADD COLUMN IF NOT EXISTS "CreatedAt" TIMESTAMPTZ NOT NULL DEFAULT NOW();

-- Courier_Tours (eski adı: Journeys) - kuryenin başlattığı tek bir sefer.
-- StartLocId nullable: sefer artık kuryenin canlı GPS'inden başlıyor (kayıtlı
-- bir Location'a bağlı olmak zorunda değil) - StartLocId sadece "biliniyorsa
-- hangi kayıtlı noktaya yakındı" bilgisini taşıyan opsiyonel/best-effort bir
-- etiket. Gerçek başlangıç konumu StartLatitude/StartLongitude'da ayrıca ham
-- koordinat olarak saklanıyor (frontend GPS'ten okuduğu değeri buraya
-- gönderiyor). EndLocId hâlâ zorunlu - hedef her zaman kayıtlı bir Location.
CREATE TABLE IF NOT EXISTS "Courier_Tours" (
    "Id" SERIAL PRIMARY KEY,
    "CourierId" INTEGER NOT NULL,
    "VehicleId" INTEGER NULL,
    "StartLocId" INTEGER NULL,
    "StartLatitude" DOUBLE PRECISION NULL,
    "StartLongitude" DOUBLE PRECISION NULL,
    "EndLocId" INTEGER NOT NULL,
    "PlannedPath" TEXT NULL,
    "PlannedDistanceMeters" DOUBLE PRECISION NULL,
    "ActualDistanceMeters" DOUBLE PRECISION NULL,
    "DistanceDeviationPercent" DOUBLE PRECISION NULL,
    "ArrivalLatitude" DOUBLE PRECISION NULL,
    "ArrivalLongitude" DOUBLE PRECISION NULL,
    "StartTime" TIMESTAMPTZ NOT NULL,
    "EndTime" TIMESTAMPTZ NULL,
    "Status" INTEGER NOT NULL,
    "CancelNotes" TEXT NULL
);

-- Var olan kurulumlarda tablo VehicleId/rota alanları olmadan yaratılmış olabilir.
ALTER TABLE "Courier_Tours" ADD COLUMN IF NOT EXISTS "VehicleId" INTEGER NULL;
ALTER TABLE "Courier_Tours" ADD COLUMN IF NOT EXISTS "PlannedPath" TEXT NULL;
ALTER TABLE "Courier_Tours" ADD COLUMN IF NOT EXISTS "PlannedDistanceMeters" DOUBLE PRECISION NULL;
ALTER TABLE "Courier_Tours" ADD COLUMN IF NOT EXISTS "ActualDistanceMeters" DOUBLE PRECISION NULL;
ALTER TABLE "Courier_Tours" ADD COLUMN IF NOT EXISTS "DistanceDeviationPercent" DOUBLE PRECISION NULL;
ALTER TABLE "Courier_Tours" ADD COLUMN IF NOT EXISTS "ArrivalLatitude" DOUBLE PRECISION NULL;
ALTER TABLE "Courier_Tours" ADD COLUMN IF NOT EXISTS "ArrivalLongitude" DOUBLE PRECISION NULL;
-- StartLocId artık zorunlu değil - var olan kurulumlarda NOT NULL olabilir.
ALTER TABLE "Courier_Tours" ALTER COLUMN "StartLocId" DROP NOT NULL;
-- Kuryenin ham GPS koordinatı - frontend'in gönderdiği StartLocId'nin 5km
-- içinde eşleşen bir Location bulamadığı durumlarda da sefer başlatılabilsin
-- diye eklendi (StartLocId artık sadece best-effort bir etiket).
ALTER TABLE "Courier_Tours" ADD COLUMN IF NOT EXISTS "StartLatitude" DOUBLE PRECISION NULL;
ALTER TABLE "Courier_Tours" ADD COLUMN IF NOT EXISTS "StartLongitude" DOUBLE PRECISION NULL;
-- Kurye "Rotayı İptal Et" derken yazdığı sebep - eskiden hiçbir yere kaydedilmiyordu
-- (frontend'in gönderdiği bir yer yoktu, not sessizce kayboluyordu).
ALTER TABLE "Courier_Tours" ADD COLUMN IF NOT EXISTS "CancelNotes" TEXT NULL;

-- Materials (eski adı: Packages) - yönetici tarafından oluşturulan tıbbi numune/paket.
CREATE TABLE IF NOT EXISTS "Materials" (
    "Id" SERIAL PRIMARY KEY,
    "Barcode" TEXT NOT NULL DEFAULT '',
    "Title" TEXT NOT NULL DEFAULT '',
    "Description" TEXT NOT NULL,
    "Priority" SMALLINT NOT NULL,
    "PickupLocId" INTEGER NOT NULL,
    "DropoffLocId" INTEGER NOT NULL,
    "AssignedCourierId" INTEGER NULL,
    "JourneyId" INTEGER NULL,
    "Status" INTEGER NOT NULL,
    "CreatedAt" TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- Var olan kurulumlarda Barcode nullable olarak yaratılmış olabilir - sahada
-- barkod okutularak tanımlandığı için artık zorunlu. Var olan null satırlar
-- önce boş string'e çekilip sonra NOT NULL kısıtı ekleniyor (idempotent).
UPDATE "Materials" SET "Barcode" = '' WHERE "Barcode" IS NULL;
ALTER TABLE "Materials" ALTER COLUMN "Barcode" SET NOT NULL;
ALTER TABLE "Materials" ALTER COLUMN "Barcode" SET DEFAULT '';

-- Var olan kurulumlarda tablo JourneyId/CreatedAt olmadan yaratılmış olabilir -
-- ADD COLUMN IF NOT EXISTS Postgres'te doğrudan destekleniyor, ayrıca DO bloğuna
-- gerek yok. CreatedAt için DEFAULT NOW(): var olan satırların gerçek oluşturulma
-- anı zaten hiç tutulmamıştı, en iyi yaklaşım migration anını kaydetmek.
ALTER TABLE "Materials" ADD COLUMN IF NOT EXISTS "JourneyId" INTEGER NULL;
ALTER TABLE "Materials" ADD COLUMN IF NOT EXISTS "CreatedAt" TIMESTAMPTZ NOT NULL DEFAULT NOW();
ALTER TABLE "Materials" ADD COLUMN IF NOT EXISTS "Title" TEXT NOT NULL DEFAULT '';

-- GPS_Logs (eski adı: TelemetryLogs) - ham GPS koordinatları.
CREATE TABLE IF NOT EXISTS "GPS_Logs" (
    "Id" BIGSERIAL PRIMARY KEY,
    "JourneyId" INTEGER NOT NULL,
    "CourierId" INTEGER NULL,
    "Latitude" DOUBLE PRECISION NOT NULL,
    "Longitude" DOUBLE PRECISION NOT NULL,
    "Timestamp" TIMESTAMPTZ NOT NULL,
    "IsSuspicious" BOOLEAN NOT NULL DEFAULT FALSE
);

-- Var olan kurulumlarda tablo IsSuspicious olmadan yaratılmış olabilir.
ALTER TABLE "GPS_Logs" ADD COLUMN IF NOT EXISTS "IsSuspicious" BOOLEAN NOT NULL DEFAULT FALSE;

-- CourierId: raporlama/canlı harita için JourneyId üzerinden Courier_Tours'a
-- join etmeden doğrudan erişim - var olan satırlar Courier_Tours'tan geriye
-- dönük dolduruluyor, sonra NOT NULL kısıtı ekleniyor (idempotent).
ALTER TABLE "GPS_Logs" ADD COLUMN IF NOT EXISTS "CourierId" INTEGER NULL;
UPDATE "GPS_Logs" gl SET "CourierId" = ct."CourierId"
    FROM "Courier_Tours" ct
    WHERE gl."JourneyId" = ct."Id" AND gl."CourierId" IS NULL;
ALTER TABLE "GPS_Logs" ALTER COLUMN "CourierId" SET NOT NULL;

-- Material_Logs (eski adı: PackageHistories) - her eylemin kalıcı kaydı.
-- KRİTİK KURAL: bu tablodan hiçbir satır silinmemeli (soft-delete bile
-- yapılmamalı) - materyalin hareketi kanunlar gereği kalıcı loglanmak zorunda
-- (Chain of Custody).
CREATE TABLE IF NOT EXISTS "Material_Logs" (
    "Id" SERIAL PRIMARY KEY,
    "JourneyId" INTEGER NOT NULL,
    "PackageId" INTEGER NOT NULL,
    "CourierId" INTEGER NULL,
    "LocationId" INTEGER NULL,
    "ActionType" INTEGER NOT NULL,
    "ActionTime" TIMESTAMPTZ NOT NULL,
    "Notes" TEXT NULL
);

-- Var olan kurulumlarda tablo LocationId olmadan yaratılmış olabilir. Nullable:
-- bu alan eklenmeden önceki kayıtlarda yok, yeni kayıtlarda handler her zaman dolduruyor.
ALTER TABLE "Material_Logs" ADD COLUMN IF NOT EXISTS "LocationId" INTEGER NULL;

-- CourierId: raporlama için JourneyId üzerinden Courier_Tours'a join etmeden
-- doğrudan erişim - var olan satırlar Courier_Tours'tan geriye dönük dolduruluyor.
ALTER TABLE "Material_Logs" ADD COLUMN IF NOT EXISTS "CourierId" INTEGER NULL;
UPDATE "Material_Logs" ml SET "CourierId" = ct."CourierId"
    FROM "Courier_Tours" ct
    WHERE ml."JourneyId" = ct."Id" AND ml."CourierId" IS NULL;
ALTER TABLE "Material_Logs" ALTER COLUMN "CourierId" SET NOT NULL;

-- ---------------------------------------------------------------------------
-- Eski (ayrı Admins/Couriers tabloları dönemi) kurulumlardan Users'a tek seferlik
-- veri taşıma. Admin ve Courier tek User modelinde birleştirildiği için bu blok
-- yalnızca yükseltme yapan geliştirme ortamlarında devreye girer - eski tablolar
-- hiç var olmadıysa (taze kurulum) tamamen no-op'tur, sonraki her başlangıçta da
-- (tablolar zaten taşınıp silindiği için) no-op'a döner.
-- ---------------------------------------------------------------------------
DO $$
BEGIN
    IF to_regclass('"Couriers"') IS NOT NULL THEN
        -- Courier Id'leri korunuyor: Vehicles/Courier_Tours/Materials bu Id'lere FK veriyor.
        -- Eski Name/Surname, Username/FullName'e taşınıyor (Name login kimliği
        -- olarak Username'e, Name+Surname birleşimi FullName'e gidiyor).
        INSERT INTO "Users" ("Id", "Role", "Username", "FullName", "Sex", "DateOfBirth", "Phone", "PasswordHash", "IsActive", "LastLat", "LastLng", "ActiveVehicleId")
        SELECT c."Id", 1, c."Name",
               TRIM(BOTH ' ' FROM CONCAT(c."Name", CASE WHEN c."Surname" IS NOT NULL AND c."Surname" <> '' THEN ' ' || c."Surname" ELSE '' END)),
               c."Sex", c."DateOfBirth", c."Phone", c."PasswordHash", c."IsActive", c."LastLat", c."LastLng", c."ActiveVehicleId"
        FROM "Couriers" c
        WHERE NOT EXISTS (SELECT 1 FROM "Users" u WHERE u."Id" = c."Id");

        -- Id'ler elle (nextval'i atlayarak) verildiği için sequence'i senkronize et -
        -- yoksa bir sonraki otomatik Id atamasında (ör. Admin taşınırken) çakışma olur.
        PERFORM setval(pg_get_serial_sequence('"Users"', 'Id'), GREATEST((SELECT COALESCE(MAX("Id"), 0) FROM "Users"), 1));
    END IF;

    IF to_regclass('"Admins"') IS NOT NULL THEN
        -- Admin Id'sinin korunmasına gerek yok: hiçbir FK Admins.Id'ye bakmıyor,
        -- oturum token'ları da zaten bellekte (SessionStore), kalıcı değil.
        INSERT INTO "Users" ("Role", "Username", "FullName", "Phone", "PasswordHash", "IsActive")
        SELECT 0, a."Name", a."Name", a."Phone", a."PasswordHash", NULL
        FROM "Admins" a
        WHERE NOT EXISTS (SELECT 1 FROM "Users" u WHERE u."Role" = 0 AND u."Username" = a."Name");
    END IF;

    IF to_regclass('"Couriers"') IS NOT NULL OR to_regclass('"Admins"') IS NOT NULL THEN
        -- Eski tablolara bakan FK'ler artık geçersiz olacak, önce onları düşürüyoruz
        -- (yenileri aşağıdaki "Users" hedefli DO bloğunda ekleniyor).
        IF EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_Vehicles_Couriers_CourierId') THEN
            ALTER TABLE "Vehicles" DROP CONSTRAINT "FK_Vehicles_Couriers_CourierId";
        END IF;
        IF EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_Journeys_Couriers_CourierId') THEN
            ALTER TABLE "Courier_Tours" DROP CONSTRAINT "FK_Journeys_Couriers_CourierId";
        END IF;
        IF EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_Packages_Couriers_AssignedCourierId') THEN
            ALTER TABLE "Materials" DROP CONSTRAINT "FK_Packages_Couriers_AssignedCourierId";
        END IF;

        -- Veri Users'a taşındı; eski tablolar (Couriers üzerindeki eski
        -- ActiveVehicleId FK'si dahil, DROP TABLE ile otomatik düşer) kaldırılıyor.
        DROP TABLE IF EXISTS "Couriers";
        DROP TABLE IF EXISTS "Admins";
    END IF;
END $$;

-- Foreign key'ler ALTER TABLE ile ayrıca ekleniyor (Users <-> Vehicles çapraz
-- referans verdiği için tablo oluşturma sırasında ikisi de henüz mevcut olmuyor);
-- DO bloğu ile idempotent hale getirildi (Postgres ADD CONSTRAINT IF NOT EXISTS'i
-- desteklemiyor).
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_Vehicles_Users_CourierId') THEN
        ALTER TABLE "Vehicles" ADD CONSTRAINT "FK_Vehicles_Users_CourierId"
            FOREIGN KEY ("CourierId") REFERENCES "Users" ("Id") ON DELETE RESTRICT;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_Users_Vehicles_ActiveVehicleId') THEN
        ALTER TABLE "Users" ADD CONSTRAINT "FK_Users_Vehicles_ActiveVehicleId"
            FOREIGN KEY ("ActiveVehicleId") REFERENCES "Vehicles" ("Id") ON DELETE RESTRICT;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_Journeys_Users_CourierId') THEN
        ALTER TABLE "Courier_Tours" ADD CONSTRAINT "FK_Journeys_Users_CourierId"
            FOREIGN KEY ("CourierId") REFERENCES "Users" ("Id") ON DELETE CASCADE;
    END IF;

    -- Journey başladığı anki araç - kalıcı bir geçmiş kaydı olduğu için Vehicle
    -- silinmeye çalışılırsa engellensin (RESTRICT), sessizce null'a düşmesin.
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_Journeys_Vehicles_VehicleId') THEN
        ALTER TABLE "Courier_Tours" ADD CONSTRAINT "FK_Journeys_Vehicles_VehicleId"
            FOREIGN KEY ("VehicleId") REFERENCES "Vehicles" ("Id") ON DELETE RESTRICT;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_Journeys_Locations_StartLocId') THEN
        ALTER TABLE "Courier_Tours" ADD CONSTRAINT "FK_Journeys_Locations_StartLocId"
            FOREIGN KEY ("StartLocId") REFERENCES "Locations" ("Id") ON DELETE RESTRICT;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_Journeys_Locations_EndLocId') THEN
        ALTER TABLE "Courier_Tours" ADD CONSTRAINT "FK_Journeys_Locations_EndLocId"
            FOREIGN KEY ("EndLocId") REFERENCES "Locations" ("Id") ON DELETE RESTRICT;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_Packages_Users_AssignedCourierId') THEN
        ALTER TABLE "Materials" ADD CONSTRAINT "FK_Packages_Users_AssignedCourierId"
            FOREIGN KEY ("AssignedCourierId") REFERENCES "Users" ("Id");
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_Packages_Locations_PickupLocId') THEN
        ALTER TABLE "Materials" ADD CONSTRAINT "FK_Packages_Locations_PickupLocId"
            FOREIGN KEY ("PickupLocId") REFERENCES "Locations" ("Id") ON DELETE RESTRICT;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_Packages_Locations_DropoffLocId') THEN
        ALTER TABLE "Materials" ADD CONSTRAINT "FK_Packages_Locations_DropoffLocId"
            FOREIGN KEY ("DropoffLocId") REFERENCES "Locations" ("Id") ON DELETE RESTRICT;
    END IF;

    -- Bir Courier_Tour birden çok Material taşıyabilir; henüz bir sefere dahil
    -- olmadıysa null kalır (AssignedCourierId ile aynı nullable-FK deseni).
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_Packages_Journeys_JourneyId') THEN
        ALTER TABLE "Materials" ADD CONSTRAINT "FK_Packages_Journeys_JourneyId"
            FOREIGN KEY ("JourneyId") REFERENCES "Courier_Tours" ("Id");
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_TelemetryLogs_Journeys_JourneyId') THEN
        ALTER TABLE "GPS_Logs" ADD CONSTRAINT "FK_TelemetryLogs_Journeys_JourneyId"
            FOREIGN KEY ("JourneyId") REFERENCES "Courier_Tours" ("Id") ON DELETE CASCADE;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_GPSLogs_Users_CourierId') THEN
        ALTER TABLE "GPS_Logs" ADD CONSTRAINT "FK_GPSLogs_Users_CourierId"
            FOREIGN KEY ("CourierId") REFERENCES "Users" ("Id") ON DELETE CASCADE;
    END IF;

    -- Material_Logs chain-of-custody: Courier_Tour/Material silinmeye çalışılırsa engellensin (RESTRICT).
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_PackageHistories_Journeys_JourneyId') THEN
        ALTER TABLE "Material_Logs" ADD CONSTRAINT "FK_PackageHistories_Journeys_JourneyId"
            FOREIGN KEY ("JourneyId") REFERENCES "Courier_Tours" ("Id") ON DELETE RESTRICT;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_PackageHistories_Packages_PackageId') THEN
        ALTER TABLE "Material_Logs" ADD CONSTRAINT "FK_PackageHistories_Packages_PackageId"
            FOREIGN KEY ("PackageId") REFERENCES "Materials" ("Id") ON DELETE RESTRICT;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_PackageHistories_Locations_LocationId') THEN
        ALTER TABLE "Material_Logs" ADD CONSTRAINT "FK_PackageHistories_Locations_LocationId"
            FOREIGN KEY ("LocationId") REFERENCES "Locations" ("Id") ON DELETE RESTRICT;
    END IF;

    -- Material_Logs chain-of-custody: eylemi yapan kurye kaydı da silinmeye
    -- çalışılırsa engellensin (RESTRICT) - GPS_Logs'un aksine burada CASCADE
    -- kullanılmıyor çünkü bu tablo asla silinmemesi gereken bir denetim kaydı.
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_PackageHistories_Users_CourierId') THEN
        ALTER TABLE "Material_Logs" ADD CONSTRAINT "FK_PackageHistories_Users_CourierId"
            FOREIGN KEY ("CourierId") REFERENCES "Users" ("Id") ON DELETE RESTRICT;
    END IF;
END $$;

CREATE INDEX IF NOT EXISTS "IX_Users_ActiveVehicleId" ON "Users" ("ActiveVehicleId");
CREATE INDEX IF NOT EXISTS "IX_Users_Role" ON "Users" ("Role");
CREATE INDEX IF NOT EXISTS "IX_Vehicles_CourierId" ON "Vehicles" ("CourierId");
CREATE INDEX IF NOT EXISTS "IX_Journeys_CourierId" ON "Courier_Tours" ("CourierId");
CREATE INDEX IF NOT EXISTS "IX_Journeys_VehicleId" ON "Courier_Tours" ("VehicleId");
CREATE INDEX IF NOT EXISTS "IX_Journeys_StartLocId" ON "Courier_Tours" ("StartLocId");
CREATE INDEX IF NOT EXISTS "IX_Journeys_EndLocId" ON "Courier_Tours" ("EndLocId");
CREATE INDEX IF NOT EXISTS "IX_Packages_AssignedCourierId" ON "Materials" ("AssignedCourierId");
CREATE INDEX IF NOT EXISTS "IX_Packages_PickupLocId" ON "Materials" ("PickupLocId");
CREATE INDEX IF NOT EXISTS "IX_Packages_DropoffLocId" ON "Materials" ("DropoffLocId");
CREATE INDEX IF NOT EXISTS "IX_Packages_JourneyId" ON "Materials" ("JourneyId");
CREATE INDEX IF NOT EXISTS "IX_GPSLogs_CourierId" ON "GPS_Logs" ("CourierId");
CREATE INDEX IF NOT EXISTS "IX_PackageHistories_JourneyId" ON "Material_Logs" ("JourneyId");
CREATE INDEX IF NOT EXISTS "IX_PackageHistories_PackageId" ON "Material_Logs" ("PackageId");
CREATE INDEX IF NOT EXISTS "IX_PackageHistories_LocationId" ON "Material_Logs" ("LocationId");
CREATE INDEX IF NOT EXISTS "IX_PackageHistories_CourierId" ON "Material_Logs" ("CourierId");

-- GetMaterialRoute barkoda göre arıyor - sık + çok seçici (tek materyale eşleşir).
CREATE INDEX IF NOT EXISTS "IX_Packages_Barcode" ON "Materials" ("Barcode");

-- Dashboard'un "bugünkü toplam materyal" filtresi bu kolona dayanıyor.
CREATE INDEX IF NOT EXISTS "IX_Packages_CreatedAt" ON "Materials" ("CreatedAt");

-- GetTelemetry ve GetMaterialRoute hep "bu sefer + bu zaman aralığı" şeklinde
-- sorguluyor - composite, tekil JourneyId index'inin (IX_TelemetryLogs_JourneyId,
-- artık gereksiz) yerini de görüyor.
CREATE INDEX IF NOT EXISTS "IX_GPSLogs_JourneyId_Timestamp" ON "GPS_Logs" ("JourneyId", "Timestamp");
DROP INDEX IF EXISTS "IX_TelemetryLogs_JourneyId";

-- Dashboard'un "bugün Delivered/Damaged/Lost olanlar" filtresi ikisini birlikte kullanıyor.
CREATE INDEX IF NOT EXISTS "IX_PackageHistories_ActionType_ActionTime" ON "Material_Logs" ("ActionType", "ActionTime");

-- Login sorgusu (AdminLogin/CourierLogin) Username'e göre arıyor - hem hız hem
-- doğruluk için UNIQUE: aynı username iki kullanıcıda olamaz. Var olan veride
-- tekrar eden username varsa (beklenmez ama olası) kısıtı atlayıp uyarı basıyoruz,
-- uygulamanın açılışını bozmuyor.
DO $$
BEGIN
    IF EXISTS (SELECT "Username" FROM "Users" GROUP BY "Username" HAVING COUNT(*) > 1) THEN
        RAISE NOTICE 'Skipping UNIQUE index on Users.Username - duplicate usernames exist in data.';
    ELSIF NOT EXISTS (SELECT 1 FROM pg_indexes WHERE indexname = 'IX_Users_Username') THEN
        CREATE UNIQUE INDEX "IX_Users_Username" ON "Users" ("Username");
    END IF;
END $$;

-- İlkel giriş kontrolü için tek admin kaydı: Username=admin, Password=simplex (hashlenmiş).
-- Id sabitlenmiyor (yukarıdaki taşıma bloğu Courier Id'lerini koruduğu için 1
-- artık başka bir kullanıcıya ait olabilir) - sadece Role=Admin hiç yoksa eklenir.
INSERT INTO "Users" ("Role", "Username", "FullName", "Phone", "PasswordHash", "IsActive")
SELECT 0, 'admin', 'admin', '', '100000./YV4z10YUt6MWaUGPjWgIA==.5Ee9u4gYbUfz0F6+HvABCrh90mKDY8awIRsX3taIIAE=', NULL
WHERE NOT EXISTS (SELECT 1 FROM "Users" WHERE "Role" = 0);
