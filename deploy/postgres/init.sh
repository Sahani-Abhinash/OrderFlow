#!/bin/sh
# Creates one database and one user per service.
set -eu

create_service_db() {
  psql -v ON_ERROR_STOP=1 -U postgres -v db="$1" -v user="$2" -v password="$3" <<'SQL'
CREATE USER :"user" WITH PASSWORD :'password';
CREATE DATABASE :"db" OWNER :"user";
-- By default every user can connect to every database
REVOKE CONNECT ON DATABASE :"db" FROM PUBLIC;
SQL
}

create_service_db orders_db orders_user "$ORDERS_DB_PASSWORD"
create_service_db inventory_db inventory_user "$INVENTORY_DB_PASSWORD"
