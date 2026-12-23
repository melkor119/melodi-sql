-- Melodi 1/3: 7 temel tablo
-- Tablolardan biri zaten varsa betik hata verir ve hiçbir şey değişmez.
SET client_encoding = 'UTF8';
BEGIN;

CREATE TABLE Kullanici (
    kullaniciID  SERIAL PRIMARY KEY,
    kullaniciAdi VARCHAR(30)  NOT NULL UNIQUE,
    eposta       VARCHAR(50)  NOT NULL UNIQUE,
    sifre        VARCHAR(100) NOT NULL,          -- parola değil, pgcrypto özeti
    rol          VARCHAR(10)  NOT NULL DEFAULT 'uye' CHECK (rol IN ('admin', 'uye'))
);

CREATE TABLE Tur (
    turID  SERIAL PRIMARY KEY,
    turAdi VARCHAR(30) NOT NULL UNIQUE
);

CREATE TABLE Sanatci (
    sanatciID  SERIAL PRIMARY KEY,
    sanatciAdi VARCHAR(50) NOT NULL,
    ulke       VARCHAR(30)
);

CREATE TABLE Album (
    albumID   SERIAL PRIMARY KEY,
    albumAdi  VARCHAR(50) NOT NULL,
    yayinYili INTEGER,
    sanatciID INTEGER NOT NULL REFERENCES Sanatci (sanatciID)
);

-- Sanatçı burada tutulmaz: Sarki -> Album -> Sanatci yoluyla bulunur (3NF).
-- turID'de ON DELETE yoktur: şarkısı olan tür silinemez.
CREATE TABLE Sarki (
    sarkiID   SERIAL PRIMARY KEY,
    sarkiAdi  VARCHAR(50)  NOT NULL,
    sure      INTEGER,                                  -- saniye
    dosyaYolu VARCHAR(200) NOT NULL,                    -- örn. muzikler/abc.mp3
    albumID   INTEGER      NOT NULL REFERENCES Album (albumID),
    turID     INTEGER      REFERENCES Tur (turID)
);

CREATE TABLE CalmaListesi (
    listeID         SERIAL PRIMARY KEY,
    listeAdi        VARCHAR(50) NOT NULL,
    olusturmaTarihi DATE        DEFAULT CURRENT_DATE,
    kullaniciID     INTEGER     NOT NULL REFERENCES Kullanici (kullaniciID)
);

-- Çoka-çok ilişki. Birleşik anahtar aynı şarkının listeye iki kez girmesini engeller.
CREATE TABLE ListeSarki (
    listeID       INTEGER NOT NULL REFERENCES CalmaListesi (listeID) ON DELETE CASCADE,
    sarkiID       INTEGER NOT NULL REFERENCES Sarki (sarkiID) ON DELETE CASCADE,
    eklenmeTarihi DATE    DEFAULT CURRENT_DATE,
    PRIMARY KEY (listeID, sarkiID)
);

COMMIT;
