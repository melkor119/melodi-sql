-- Melodi 3/3: örnek veri
-- Yalnızca boş tablolara yüklenir; veri varsa betik hata verir ve hiçbir şey değişmez.
-- Hesaplar yalnızca yerel tanıtım içindir. Süreler yaklaşıktır.
-- MP3 dosyaları dahil değildir: dosyaYolu sütunundaki adlarla wwwroot/muzikler'e konmalıdır.
SET client_encoding = 'UTF8';
BEGIN;

DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM Kullanici) OR EXISTS (SELECT 1 FROM Tur)
       OR EXISTS (SELECT 1 FROM Sanatci) OR EXISTS (SELECT 1 FROM Album)
       OR EXISTS (SELECT 1 FROM Sarki) OR EXISTS (SELECT 1 FROM CalmaListesi) THEN
        RAISE EXCEPTION 'Tablolar boş değil, örnek veri yüklenmedi.';
    END IF;
END;
$$;

INSERT INTO Kullanici (kullaniciAdi, eposta, sifre, rol) VALUES
    ('admin',  'admin@example.com',  crypt('Admin123!', gen_salt('bf')), 'admin'),
    ('ayse',   'ayse@example.com',   crypt('Uye12345!', gen_salt('bf')), 'uye'),
    ('mehmet', 'mehmet@example.com', crypt('Uye12345!', gen_salt('bf')), 'uye');

-- Klasik türünde şarkı yoktur: tür silmenin başarılı hâlini göstermek için.
INSERT INTO Tur (turAdi) VALUES
    ('Pop'), ('Rock'), ('Anadolu Rock'), ('Rap'), ('Caz'), ('Klasik');

INSERT INTO Sanatci (sanatciAdi, ulke) VALUES
    ('Tarkan', 'Türkiye'), ('Sezen Aksu', 'Türkiye'), ('Barış Manço', 'Türkiye'),
    ('Duman', 'Türkiye'), ('maNga', 'Türkiye'), ('Ceza', 'Türkiye'),
    ('Queen', 'Birleşik Krallık'), ('Michael Jackson', 'ABD'), ('Miles Davis', 'ABD');

INSERT INTO Album (albumAdi, yayinYili, sanatciID)
SELECT v.albumAdi, v.yayinYili, s.sanatciID
FROM (VALUES
    ('Ölürüm Sana', 1997, 'Tarkan'),
    ('Karma', 2001, 'Tarkan'),
    ('Gülümse', 1991, 'Sezen Aksu'),
    ('Yeni Bir Gün', 1979, 'Barış Manço'),
    ('Sözüm Meclisten Dışarı', 1981, 'Barış Manço'),
    ('Belki Alışman Lazım', 2002, 'Duman'),
    ('maNga', 2004, 'maNga'),
    ('Rapstar', 2004, 'Ceza'),
    ('A Night at the Opera', 1975, 'Queen'),
    ('Thriller', 1982, 'Michael Jackson'),
    ('Kind of Blue', 1959, 'Miles Davis')
) AS v (albumAdi, yayinYili, sanatciAdi)
JOIN Sanatci s ON s.sanatciAdi = v.sanatciAdi;

-- Şarkılar uygulamanın da kullandığı prosedürle eklenir.
DO $$
DECLARE
    v_pop     INTEGER := (SELECT turID FROM Tur WHERE turAdi = 'Pop');
    v_rock    INTEGER := (SELECT turID FROM Tur WHERE turAdi = 'Rock');
    v_anadolu INTEGER := (SELECT turID FROM Tur WHERE turAdi = 'Anadolu Rock');
    v_rap     INTEGER := (SELECT turID FROM Tur WHERE turAdi = 'Rap');
    v_caz     INTEGER := (SELECT turID FROM Tur WHERE turAdi = 'Caz');
BEGIN
    CALL sp_sarki_ekle('Şımarık', 'Tarkan', 'Ölürüm Sana', v_pop, 235, 'muzikler/simarik.mp3');
    CALL sp_sarki_ekle('Kuzu Kuzu', 'Tarkan', 'Karma', v_pop, 230, 'muzikler/kuzu-kuzu.mp3');
    CALL sp_sarki_ekle('Hadi Bakalım', 'Sezen Aksu', 'Gülümse', v_pop, 270, 'muzikler/hadi-bakalim.mp3');
    CALL sp_sarki_ekle('Gülümse', 'Sezen Aksu', 'Gülümse', v_pop, 280, 'muzikler/gulumse.mp3');
    CALL sp_sarki_ekle('Sarı Çizmeli Mehmet Ağa', 'Barış Manço', 'Yeni Bir Gün', v_anadolu, 240, 'muzikler/sari-cizmeli-mehmet-aga.mp3');
    CALL sp_sarki_ekle('Gülpembe', 'Barış Manço', 'Sözüm Meclisten Dışarı', v_anadolu, 290, 'muzikler/gulpembe.mp3');
    CALL sp_sarki_ekle('Her Şeyi Yak', 'Duman', 'Belki Alışman Lazım', v_rock, 260, 'muzikler/her-seyi-yak.mp3');
    CALL sp_sarki_ekle('Bir Kadın Çizeceksin', 'maNga', 'maNga', v_rock, 220, 'muzikler/bir-kadin-cizeceksin.mp3');
    CALL sp_sarki_ekle('Neyim Var Ki', 'Ceza', 'Rapstar', v_rap, 250, 'muzikler/neyim-var-ki.mp3');
    CALL sp_sarki_ekle('Bohemian Rhapsody', 'Queen', 'A Night at the Opera', v_rock, 355, 'muzikler/bohemian-rhapsody.mp3');
    CALL sp_sarki_ekle('Billie Jean', 'Michael Jackson', 'Thriller', v_pop, 294, 'muzikler/billie-jean.mp3');
    CALL sp_sarki_ekle('So What', 'Miles Davis', 'Kind of Blue', v_caz, 562, 'muzikler/so-what.mp3');
END;
$$;

INSERT INTO CalmaListesi (listeAdi, kullaniciID)
SELECT v.listeAdi, k.kullaniciID
FROM (VALUES ('Yol Şarkıları', 'ayse'), ('Ders Çalışırken', 'mehmet')) AS v (listeAdi, kullaniciAdi)
JOIN Kullanici k ON k.kullaniciAdi = v.kullaniciAdi;

INSERT INTO ListeSarki (listeID, sarkiID)
SELECT l.listeID, s.sarkiID
FROM (VALUES ('Yol Şarkıları', 'Gülpembe'), ('Yol Şarkıları', 'Şımarık'),
             ('Ders Çalışırken', 'So What')) AS v (listeAdi, sarkiAdi)
JOIN CalmaListesi l ON l.listeAdi = v.listeAdi
JOIN Sarki s ON s.sarkiAdi = v.sarkiAdi;

INSERT INTO Begeni (kullaniciID, sarkiID)
SELECT k.kullaniciID, s.sarkiID
FROM (VALUES ('ayse', 'Gülpembe'), ('ayse', 'Billie Jean'), ('mehmet', 'So What')) AS v (kullaniciAdi, sarkiAdi)
JOIN Kullanici k ON k.kullaniciAdi = v.kullaniciAdi
JOIN Sarki s ON s.sarkiAdi = v.sarkiAdi;

-- Bohemian Rhapsody toplamda birincidir ama dinlemeleri eskidir:
-- haftalık listenin toplam sayıdan farklı olduğunu gösterir.
INSERT INTO DinlemeKaydi (kullaniciID, sarkiID, dinlemeZamani)
SELECT k.kullaniciID, s.sarkiID, LOCALTIMESTAMP - v.gunOnce * INTERVAL '1 day'
FROM (VALUES
    ('Gülpembe', 'ayse', 1, 9),
    ('Billie Jean', 'mehmet', 2, 7),
    ('Şımarık', 'ayse', 3, 6),
    ('So What', 'mehmet', 1, 4),
    ('Her Şeyi Yak', 'ayse', 4, 3),
    ('Neyim Var Ki', 'mehmet', 5, 2),
    ('Bohemian Rhapsody', 'ayse', 20, 15)
) AS v (sarkiAdi, kullaniciAdi, gunOnce, adet)
JOIN Sarki s ON s.sarkiAdi = v.sarkiAdi
JOIN Kullanici k ON k.kullaniciAdi = v.kullaniciAdi
CROSS JOIN LATERAL generate_series(1, v.adet);

COMMIT;
