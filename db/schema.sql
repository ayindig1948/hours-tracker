CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" TEXT NOT NULL CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY,
    "ProductVersion" TEXT NOT NULL
);

BEGIN TRANSACTION;

CREATE TABLE "Clients" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Clients" PRIMARY KEY AUTOINCREMENT,
    "Name" TEXT NOT NULL,
    "Notes" TEXT NULL,
    "IsActive" INTEGER NOT NULL,
    "CreatedUtc" TEXT NOT NULL
);

CREATE TABLE "People" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_People" PRIMARY KEY AUTOINCREMENT,
    "Name" TEXT NOT NULL,
    "Email" TEXT NULL,
    "DefaultRateCents" INTEGER NOT NULL,
    "IsActive" INTEGER NOT NULL,
    "CreatedUtc" TEXT NOT NULL
);

CREATE TABLE "Projects" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Projects" PRIMARY KEY AUTOINCREMENT,
    "ClientId" INTEGER NOT NULL,
    "Name" TEXT NOT NULL,
    "RateCents" INTEGER NULL,
    "BillableByDefault" INTEGER NOT NULL,
    "IsActive" INTEGER NOT NULL,
    "CreatedUtc" TEXT NOT NULL,
    CONSTRAINT "FK_Projects_Clients_ClientId" FOREIGN KEY ("ClientId") REFERENCES "Clients" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "TimeEntries" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_TimeEntries" PRIMARY KEY AUTOINCREMENT,
    "PersonId" INTEGER NOT NULL,
    "ProjectId" INTEGER NOT NULL,
    "Date" TEXT NOT NULL,
    "Minutes" INTEGER NOT NULL,
    "Description" TEXT NULL,
    "IsBillable" INTEGER NOT NULL,
    "RateCents" INTEGER NULL,
    "IsInvoiced" INTEGER NOT NULL,
    "CreatedUtc" TEXT NOT NULL,
    "UpdatedUtc" TEXT NOT NULL,
    CONSTRAINT "FK_TimeEntries_People_PersonId" FOREIGN KEY ("PersonId") REFERENCES "People" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_TimeEntries_Projects_ProjectId" FOREIGN KEY ("ProjectId") REFERENCES "Projects" ("Id") ON DELETE RESTRICT
);

CREATE UNIQUE INDEX "IX_Clients_Name" ON "Clients" ("Name");

CREATE INDEX "IX_People_Name" ON "People" ("Name");

CREATE UNIQUE INDEX "IX_Projects_ClientId_Name" ON "Projects" ("ClientId", "Name");

CREATE INDEX "IX_TimeEntries_PersonId_Date" ON "TimeEntries" ("PersonId", "Date");

CREATE INDEX "IX_TimeEntries_ProjectId_Date" ON "TimeEntries" ("ProjectId", "Date");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261225170004_InitialCreate', '8.0.11');

COMMIT;

