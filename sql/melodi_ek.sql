-- Melodi 2/3: ek tablolar, fonksiyonlar, prosedürler ve tetikleyiciler
-- Temel tablolardaki tek değişiklik: Sarki tablosuna dinlenmeSayisi sütunu.
-- Nesnelerden biri zaten varsa betik hata verir ve hiçbir şey değişmez.
SET client_encoding = 'UTF8';
BEGIN;

CREATE EXTENSION IF NOT EXISTS pgcrypto;   -- crypt() ve gen_salt() için

-- ---------------------------------------------------------------- TABLOLAR

-- Bilerek tekrarlanan veri: DinlemeKaydi'ndan COUNT(*) ile hesaplanabilir,
-- ama her listelemede saymamak için saklanır. trg_dinleme_sayac güncel tutar.
ALTER TABLE Sarki ADD COLUMN dinlenmeSayisi INTEGER NOT NULL DEFAULT 0;

CREATE TABLE Begeni (
    kullaniciID   INTEGER NOT NULL REFERENCES Kullanici (kullaniciID) ON DELETE CASCADE,
    sarkiID       INTEGER NOT NULL REFERENCES Sarki (sarkiID) ON DELETE CASCADE,
    begenmeTarihi DATE    NOT NULL DEFAULT CURRENT_DATE,
    PRIMARY KEY (kullaniciID, sarkiID)
);

CREATE TABLE DinlemeKaydi (
    kayitID       SERIAL PRIMARY KEY,
    kullaniciID   INTEGER   NOT NULL REFERENCES Kullanici (kullaniciID) ON DELETE CASCADE,
    sarkiID       INTEGER   NOT NULL REFERENCES Sarki (sarkiID) ON DELETE CASCADE,
    dinlemeZamani TIMESTAMP NOT NULL DEFAULT LOCALTIMESTAMP
);

-- Haftalık liste tarihe göre süzdüğü için
CREATE INDEX idx_dinleme_zaman ON DinlemeKaydi (dinlemeZamani);

-- ------------------------------------------------------------ FONKSİYONLAR

-- Son 7 günde en çok dinlenen şarkılar
CREATE FUNCTION fn_haftanin_sarkilari(p_adet INTEGER DEFAULT 5)
RETURNS TABLE (sarkiID INTEGER, sarkiAdi VARCHAR, sanatciAdi VARCHAR,
               sure INTEGER, dosyaYolu VARCHAR, haftalikDinlenme BIGINT)
LANGUAGE sql STABLE
AS $$
    SELECT s.sarkiID, s.sarkiAdi, sn.sanatciAdi, s.sure, s.dosyaYolu, COUNT(*)
    FROM DinlemeKaydi d
    JOIN Sarki   s  ON s.sarkiID    = d.sarkiID
    JOIN Album   a  ON a.albumID    = s.albumID
    JOIN Sanatci sn ON sn.sanatciID = a.sanatciID
    WHERE d.dinlemeZamani >= LOCALTIMESTAMP - INTERVAL '7 days'
    GROUP BY s.sarkiID, sn.sanatciID
    ORDER BY COUNT(*) DESC, s.sarkiAdi
    LIMIT p_adet;
$$;

-- Adı verilen sanatçıyı ve albümü bulur, yoksa ekler; albümün ID'sini döndürür.
-- Var olan bir sanatçının veya albümün adını hiçbir zaman değiştirmez.
CREATE FUNCTION fn_album_bul_veya_ekle(p_sanatciAdi TEXT, p_albumAdi TEXT)
RETURNS INTEGER
LANGUAGE plpgsql
AS $$
DECLARE
    v_sanatciID INTEGER;
    v_albumID   INTEGER;
BEGIN
    IF COALESCE(TRIM(p_sanatciAdi), '') = '' THEN
        RAISE EXCEPTION 'Sanatçı adı boş olamaz.';
    END IF;
    IF COALESCE(TRIM(p_albumAdi), '') = '' THEN
        RAISE EXCEPTION 'Albüm adı boş olamaz.';
    END IF;

    SELECT sanatciID INTO v_sanatciID
    FROM Sanatci
    WHERE LOWER(sanatciAdi) = LOWER(TRIM(p_sanatciAdi))
    ORDER BY sanatciID LIMIT 1;

    IF v_sanatciID IS NULL THEN
        INSERT INTO Sanatci (sanatciAdi) VALUES (TRIM(p_sanatciAdi))
        RETURNING sanatciID INTO v_sanatciID;
    END IF;

    SELECT albumID INTO v_albumID
    FROM Album
    WHERE LOWER(albumAdi) = LOWER(TRIM(p_albumAdi)) AND sanatciID = v_sanatciID
    ORDER BY albumID LIMIT 1;

    IF v_albumID IS NULL THEN
        INSERT INTO Album (albumAdi, sanatciID) VALUES (TRIM(p_albumAdi), v_sanatciID)
        RETURNING albumID INTO v_albumID;
    END IF;

    RETURN v_albumID;
END;
$$;

-- ------------------------------------------------------------- PROSEDÜRLER

CREATE PROCEDURE sp_sarki_ekle(p_sarkiAdi TEXT, p_sanatciAdi TEXT, p_albumAdi TEXT,
                               p_turID INTEGER, p_sure INTEGER, p_dosyaYolu TEXT)
LANGUAGE plpgsql
AS $$
BEGIN
    IF COALESCE(TRIM(p_sarkiAdi), '') = '' THEN
        RAISE EXCEPTION 'Şarkı adı boş olamaz.';
    END IF;
    IF p_turID IS NULL THEN
        RAISE EXCEPTION 'Tür seçilmelidir.';
    END IF;
    IF p_sure IS NULL OR p_sure <= 0 THEN
        RAISE EXCEPTION 'Şarkı süresi geçersiz.';
    END IF;

    INSERT INTO Sarki (sarkiAdi, sure, dosyaYolu, albumID, turID)
    VALUES (TRIM(p_sarkiAdi), p_sure, p_dosyaYolu,
            fn_album_bul_veya_ekle(p_sanatciAdi, p_albumAdi), p_turID);
END;
$$;

-- Yalnızca bu şarkının bağlı olduğu albüm değişir; diğer şarkılar etkilenmez.
CREATE PROCEDURE sp_sarki_guncelle(p_sarkiID INTEGER, p_sarkiAdi TEXT, p_sanatciAdi TEXT,
                                   p_albumAdi TEXT, p_turID INTEGER)
LANGUAGE plpgsql
AS $$
BEGIN
    IF COALESCE(TRIM(p_sarkiAdi), '') = '' THEN
        RAISE EXCEPTION 'Şarkı adı boş olamaz.';
    END IF;
    IF p_turID IS NULL THEN
        RAISE EXCEPTION 'Tür seçilmelidir.';
    END IF;

    UPDATE Sarki
    SET sarkiAdi = TRIM(p_sarkiAdi),
        albumID  = fn_album_bul_veya_ekle(p_sanatciAdi, p_albumAdi),
        turID    = p_turID
    WHERE sarkiID = p_sarkiID;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Şarkı bulunamadı.';
    END IF;
END;
$$;

-- p_kullaniciID: işlemi yapan kullanıcı. Liste ona ait değilse reddedilir.
CREATE PROCEDURE sp_listeye_ekle(p_kullaniciID INTEGER, p_listeID INTEGER, p_sarkiID INTEGER)
LANGUAGE plpgsql
AS $$
DECLARE
    v_sahipID INTEGER;
BEGIN
    SELECT kullaniciID INTO v_sahipID FROM CalmaListesi WHERE listeID = p_listeID;

    IF v_sahipID IS NULL THEN
        RAISE EXCEPTION 'Çalma listesi bulunamadı.';
    END IF;
    IF v_sahipID IS DISTINCT FROM p_kullaniciID THEN
        RAISE EXCEPTION 'Bu çalma listesi size ait değil.';
    END IF;

    INSERT INTO ListeSarki (listeID, sarkiID) VALUES (p_listeID, p_sarkiID);
EXCEPTION
    WHEN unique_violation THEN
        RAISE EXCEPTION 'Bu şarkı zaten listede.';
    WHEN foreign_key_violation THEN
        RAISE EXCEPTION 'Şarkı bulunamadı.';
END;
$$;

-- ----------------------------------------------------------- TETİKLEYİCİLER

-- dinlenmeSayisi her zaman DinlemeKaydi'ndaki satır sayısına eşit kalır.
CREATE FUNCTION fn_dinleme_sayac() RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    IF TG_OP = 'INSERT' THEN
        UPDATE Sarki SET dinlenmeSayisi = dinlenmeSayisi + 1 WHERE sarkiID = NEW.sarkiID;
    ELSE
        UPDATE Sarki SET dinlenmeSayisi = dinlenmeSayisi - 1 WHERE sarkiID = OLD.sarkiID;
    END IF;
    RETURN NULL;   -- AFTER tetikleyicisinde dönüş değeri kullanılmaz
END;
$$;

CREATE TRIGGER trg_dinleme_sayac
AFTER INSERT OR DELETE ON DinlemeKaydi
FOR EACH ROW EXECUTE FUNCTION fn_dinleme_sayac();

-- Sistemde en az bir admin kalmalıdır.
CREATE FUNCTION fn_son_admin() RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    IF OLD.rol = 'admin'
       AND (TG_OP = 'DELETE' OR NEW.rol <> 'admin')
       AND NOT EXISTS (SELECT 1 FROM Kullanici
                       WHERE rol = 'admin' AND kullaniciID <> OLD.kullaniciID) THEN
        RAISE EXCEPTION 'Son admin silinemez veya üyeye dönüştürülemez.';
    END IF;

    IF TG_OP = 'DELETE' THEN
        RETURN OLD;
    END IF;
    RETURN NEW;
END;
$$;

CREATE TRIGGER trg_son_admin
BEFORE UPDATE OF rol OR DELETE ON Kullanici
FOR EACH ROW EXECUTE FUNCTION fn_son_admin();

COMMIT;
