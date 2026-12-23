-- Read-only inspection of the muzik_mp3 database.
-- It changes nothing and does not read any rows from kullanici (only counts them).
\set ON_ERROR_STOP on
\pset pager off

\qecho '== DATABASES =='
SELECT datname, pg_encoding_to_char(encoding) AS encoding, datcollate
FROM pg_database WHERE NOT datistemplate ORDER BY datname;

-- If this database does not exist, the script stops here.
\connect muzik_mp3
SET default_transaction_read_only = on;

\qecho '== COLUMNS =='
SELECT table_name, column_name, data_type, character_maximum_length AS len,
       is_nullable, column_default
FROM information_schema.columns
WHERE table_schema = 'public'
ORDER BY table_name, ordinal_position;

\qecho '== CONSTRAINTS =='
SELECT conrelid::regclass AS table_name, conname, pg_get_constraintdef(oid) AS definition
FROM pg_constraint
WHERE connamespace = 'public'::regnamespace AND conrelid <> 0
ORDER BY 1, 2;

\qecho '== INDEXES =='
SELECT tablename, indexdef FROM pg_indexes WHERE schemaname = 'public' ORDER BY 1, 2;

\qecho '== VIEWS =='
SELECT viewname, definition FROM pg_views WHERE schemaname = 'public';

\qecho '== EXTENSIONS =='
SELECT extname, extversion FROM pg_extension;

\qecho '== TRIGGERS =='
SELECT tgrelid::regclass AS table_name, pg_get_triggerdef(oid) AS definition
FROM pg_trigger WHERE NOT tgisinternal;

\qecho '== FUNCTIONS AND PROCEDURES (extension functions excluded) =='
\pset format unaligned
\pset tuples_only on
SELECT pg_get_functiondef(p.oid) || E'\n---'
FROM pg_proc p
WHERE p.pronamespace = 'public'::regnamespace
  AND p.prokind IN ('f', 'p')
  AND NOT EXISTS (SELECT 1 FROM pg_depend d WHERE d.objid = p.oid AND d.deptype = 'e');

\qecho '== ROW COUNTS =='
SELECT format('SELECT %L, count(*) FROM public.%I', tablename, tablename)
FROM pg_tables WHERE schemaname = 'public' ORDER BY tablename
\gexec

\qecho '== DONE =='
