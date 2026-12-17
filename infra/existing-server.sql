-- MathKX's own database and user on a PostgreSQL server that other systems use too (README.md in this folder).
-- Run it once, as the server's administrator, with the password in the psql variable "password".
-- The user owns its database and nothing else. No other user can connect to that database, except the administrator.
\set ON_ERROR_STOP on

CREATE ROLE mathkx LOGIN PASSWORD :'password' CONNECTION LIMIT 35;
GRANT mathkx TO CURRENT_USER; -- Azure's administrator is no superuser, and must be a member to give the user a database
CREATE DATABASE mathkx OWNER mathkx ENCODING 'UTF8' TEMPLATE template0;
REVOKE ALL ON DATABASE mathkx FROM PUBLIC;

-- In Azure, the schema "public" belongs to the administrators, so owning the database is not enough to make tables in it.
\connect mathkx
GRANT CREATE ON SCHEMA public TO mathkx;
