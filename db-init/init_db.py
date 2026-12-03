import os
import re
import secrets
import time
from datetime import date, timedelta
from pathlib import Path
import bcrypt
import pymssql

TABLE_ORDER = [
    "PRODUCT",
    "MATERIALS",
    "EXPENCES",
    "PRICE_LIST",
    "BOM",
    "OTHER_EXPENCES",
    "USERS",
    "REFRESH_TOKENS",
    "MODELS_3D",
    "USER_MODEL_LIST",
]

PROCEDURE_ORDER = [
    "usp_AddExpense",
    "usp_AddProduct",
    "usp_AddMaterialWithPrice",
    "usp_UpsertBOMItem",
    "usp_UpsertProductExpense",
    "usp_DeleteProduct",
    "usp_GetProductCost",
]


def get_required_env(name: str) -> str:
    value = os.environ.get(name, "").strip()
    if not value:
        raise RuntimeError(f"Missing required environment variable: {name}")
    return value


def split_go_batches(sql_text: str) -> list[str]:
    batches = re.split(r"^\s*GO\s*$", sql_text, flags=re.IGNORECASE | re.MULTILINE)
    return [batch.strip() for batch in batches if batch.strip()]


def connect_with_retry(host: str, port: int, password: str, database: str = "master"):
    last_error = None
    for attempt in range(1, 31):
        try:
            conn = pymssql.connect(
                server=host,
                port=port,
                user="sa",
                password=password,
                database=database,
                autocommit=True,
            )
            return conn
        except Exception as exc:
            last_error = exc
            print(f"Waiting for SQL Server ({attempt}/30): {exc}")
            time.sleep(2)
    raise RuntimeError(f"Could not connect to SQL Server: {last_error}")


def ensure_database(conn, db_name: str) -> None:
    safe_name = db_name.replace("]", "]]")
    with conn.cursor() as cursor:
        cursor.execute(
            f"IF DB_ID(N'{db_name}') IS NULL CREATE DATABASE [{safe_name}];"
        )
    print(f"Database '{db_name}' is ready.")


def apply_tables(conn, dbo_dir: Path) -> None:
    tables_dir = dbo_dir / "Tables"
    with conn.cursor() as cursor:
        for table_name in TABLE_ORDER:
            cursor.execute(
                "SELECT OBJECT_ID(%s, 'U')",
                (f"dbo.{table_name}",),
            )
            if cursor.fetchone()[0] is not None:
                continue

            sql_file = tables_dir / f"{table_name}.sql"
            sql_text = sql_file.read_text(encoding="utf-8-sig")
            for batch in split_go_batches(sql_text):
                cursor.execute(batch)
            print(f"Created table dbo.{table_name}.")


def apply_procedures(conn, dbo_dir: Path) -> None:
    procs_dir = dbo_dir / "Stored Procedures"
    with conn.cursor() as cursor:
        for proc_name in PROCEDURE_ORDER:
            sql_file = procs_dir / f"{proc_name}.sql"
            sql_text = sql_file.read_text(encoding="utf-8-sig")
            sql_text = re.sub(
                r"\bCREATE\s+PROCEDURE\b",
                "CREATE OR ALTER PROCEDURE",
                sql_text,
                count=1,
                flags=re.IGNORECASE,
            )
            for batch in split_go_batches(sql_text):
                cursor.execute(batch)
            print(f"Applied procedure dbo.{proc_name}.")


def seed_user(conn, email: str, password: str, first_name: str, last_name: str, role: str) -> None:
    with conn.cursor() as cursor:
        cursor.execute("SELECT USER_ID FROM dbo.USERS WHERE EMAIL = %s", (email,))
        if cursor.fetchone() is not None:
            print(f"{role} user '{email}' already exists.")
            return

        # Hash password with BCrypt compatible with BCrypt.Net-Next
        password_hash = bcrypt.hashpw(
            password.encode("utf-8"), bcrypt.gensalt(rounds=11)
        ).decode("utf-8")

        cursor.execute(
            """
            INSERT INTO dbo.USERS (EMAIL, PASSWORD_HASH, FIRST_NAME, LAST_NAME, ROLE, IS_ACTIVE)
            VALUES (%s, %s, %s, %s, %s, 1)
            """,
            (email, password_hash, first_name, last_name, role),
        )
        print(f"Seeded default {role} user '{email}'.")


def seed_default_users(conn) -> None:
    seed_user(
        conn,
        get_required_env("ADMIN_EMAIL"),
        get_required_env("ADMIN_PASSWORD"),
        get_required_env("ADMIN_FIRST_NAME"),
        get_required_env("ADMIN_LAST_NAME"),
        "Administrator",
    )

    user_email = os.environ.get("USER_EMAIL", "").strip()
    user_password = os.environ.get("USER_PASSWORD", "").strip()
    if user_email and user_password:
        seed_user(
            conn,
            user_email,
            user_password,
            os.environ.get("USER_FIRST_NAME", "Standard").strip() or "Standard",
            os.environ.get("USER_LAST_NAME", "User").strip() or "User",
            "User",
        )


SAMPLE_MATERIALS = [
    ("PLA Filament", "Standard biodegradable 3D printing filament", "kg", 1.24, [19.50, 20.20, 21.00, 20.80, 22.00]),
    ("PETG Filament", "Durable chemical-resistant 3D printing filament", "kg", 1.27, [23.00, 24.10, 24.80, 25.50, 26.00]),
    ("ABS Filament", "Heat-resistant engineering thermoplastic", "kg", 1.04, [21.50, 22.00, 22.90, 23.40, 24.00]),
    ("TPU 95A Flexible", "Flexible elastomer filament for gaskets and dampers", "kg", 1.21, [34.00, 35.20, 36.00, 37.10, 38.00]),
    ("Nylon PA12", "High-strength industrial polyamide", "kg", 1.01, [59.00, 61.50, 62.00, 63.80, 65.00]),
    ("Photopolymer Resin", "High-detail SLA/DLP resin", "kg", 1.12, [38.50, 39.00, 40.20, 41.00, 42.00]),
    ("Aluminum 6061", "Lightweight CNC machining alloy", "kg", 2.70, [16.20, 17.00, 17.40, 18.10, 18.50]),
    ("Stainless Steel 316L", "Corrosion-resistant industrial steel", "kg", 7.99, [26.00, 26.80, 27.50, 28.20, 29.00]),
]

SAMPLE_CUBE_STL = """solid Cube
  facet normal 0 0 -1
    outer loop
      vertex 0 0 0
      vertex 10 10 0
      vertex 10 0 0
    endloop
  endfacet
  facet normal 0 0 -1
    outer loop
      vertex 0 0 0
      vertex 0 10 0
      vertex 10 10 0
    endloop
  endfacet
  facet normal 0 0 1
    outer loop
      vertex 0 0 10
      vertex 10 0 10
      vertex 10 10 10
    endloop
  endfacet
  facet normal 0 0 1
    outer loop
      vertex 0 0 10
      vertex 10 10 10
      vertex 0 10 10
    endloop
  endfacet
  facet normal 0 -1 0
    outer loop
      vertex 0 0 0
      vertex 10 0 0
      vertex 10 0 10
    endloop
  endfacet
  facet normal 0 -1 0
    outer loop
      vertex 0 0 0
      vertex 10 0 10
      vertex 0 0 10
    endloop
  endfacet
  facet normal 0 1 0
    outer loop
      vertex 0 10 0
      vertex 10 10 10
      vertex 10 10 0
    endloop
  endfacet
  facet normal 0 1 0
    outer loop
      vertex 0 10 0
      vertex 0 10 10
      vertex 10 10 10
    endloop
  endfacet
  facet normal -1 0 0
    outer loop
      vertex 0 0 0
      vertex 0 0 10
      vertex 0 10 10
    endloop
  endfacet
  facet normal -1 0 0
    outer loop
      vertex 0 0 0
      vertex 0 10 10
      vertex 0 10 0
    endloop
  endfacet
  facet normal 1 0 0
    outer loop
      vertex 10 0 0
      vertex 10 10 0
      vertex 10 10 10
    endloop
  endfacet
  facet normal 1 0 0
    outer loop
      vertex 10 0 0
      vertex 10 10 10
      vertex 10 0 10
    endloop
  endfacet
endsolid Cube
"""


def seed_sample_catalog(conn) -> None:
    today = date.today()
    with conn.cursor() as cursor:
        cursor.execute("SELECT COUNT(*) FROM dbo.MATERIALS")
        if cursor.fetchone()[0] == 0:
            for name, desc, measure, density, prices in SAMPLE_MATERIALS:
                first_date = today - timedelta(days=120)
                cursor.execute(
                    """
                    DECLARE @NewId NUMERIC;
                    EXEC dbo.usp_AddMaterialWithPrice
                        @MaterialName = %s,
                        @MaterialDescription = %s,
                        @MaterialMeasure = %s,
                        @MaterialDensity = %s,
                        @InitialPrice = %s,
                        @PriceDate = %s,
                        @NewMaterialID = @NewId OUTPUT;
                    SELECT @NewId;
                    """,
                    (name, desc, measure, density, prices[0], first_date),
                )
                mat_id = cursor.fetchone()[0]
                for idx, price_val in enumerate(prices[1:], start=1):
                    p_date = today - timedelta(days=120 - idx * 30)
                    cursor.execute(
                        """
                        INSERT INTO dbo.PRICE_LIST (MATERIAL_ID, PRICE_DATE, PRICE_PRICE)
                        VALUES (%s, %s, %s)
                        """,
                        (mat_id, p_date, price_val),
                    )
            print(f"Seeded {len(SAMPLE_MATERIALS)} sample materials with price history.")


def seed_sample_cube_model(conn) -> None:
    sample_owner_email = "BillOfMaterials@local"
    storage_base = Path(os.environ.get("MODEL_STORAGE_PATH", "/data/models"))

    with conn.cursor() as cursor:
        cursor.execute("SELECT USER_ID FROM dbo.USERS WHERE EMAIL = %s", (sample_owner_email,))
        row = cursor.fetchone()
        if row is None:
            random_pw = secrets.token_urlsafe(24)
            pw_hash = bcrypt.hashpw(random_pw.encode("utf-8"), bcrypt.gensalt(rounds=11)).decode("utf-8")
            cursor.execute(
                """
                INSERT INTO dbo.USERS (EMAIL, PASSWORD_HASH, FIRST_NAME, LAST_NAME, ROLE, IS_ACTIVE)
                OUTPUT INSERTED.USER_ID
                VALUES (%s, %s, 'Bill of', 'Materials', 'User', 1)
                """,
                (sample_owner_email, pw_hash),
            )
            owner_id = cursor.fetchone()[0]
            print(f"Seeded sample owner user '{sample_owner_email}'.")
        else:
            owner_id = row[0]

        cursor.execute(
            "SELECT MODEL_ID FROM dbo.MODELS_3D WHERE OWNER_USER_ID = %s AND NAME = 'Cube'",
            (owner_id,),
        )
        if cursor.fetchone() is not None:
            return

        rel_path = f"{owner_id}/sample-cube.stl"
        full_path = storage_base / rel_path
        full_path.parent.mkdir(parents=True, exist_ok=True)
        stl_bytes = SAMPLE_CUBE_STL.encode("utf-8")
        full_path.write_bytes(stl_bytes)

        cursor.execute(
            """
            INSERT INTO dbo.MODELS_3D (
                OWNER_USER_ID, NAME, DESCRIPTION, CATEGORY, FILE_FORMAT, STORAGE_PATH,
                FILE_SIZE_BYTES, VOLUME_CM3, SURFACE_AREA_CM2, DIM_X_MM, DIM_Y_MM, DIM_Z_MM,
                TRIANGLE_COUNT, IS_PUBLIC
            )
            VALUES (%s, 'Cube', '10x10x10 mm calibration cube', 'Calibration', 'STL', %s,
                    %s, 1.0000, 6.0000, 10.0000, 10.0000, 10.0000, 12, 1)
            """,
            (owner_id, rel_path, len(stl_bytes)),
        )
        print("Seeded sample 'Cube' 3D model owned by 'BillOfMaterials@local'.")


def main() -> None:
    host = os.environ.get("DB_HOST", "sqlserver").strip()
    port = int(os.environ.get("DB_PORT", "1433").strip())
    db_name = get_required_env("DB_NAME")
    sa_password = get_required_env("MSSQL_SA_PASSWORD")
    dbo_dir = Path(os.environ.get("DBO_DIR", "/dbo"))

    master_conn = connect_with_retry(host, port, sa_password, "master")
    try:
        ensure_database(master_conn, db_name)
    finally:
        master_conn.close()

    db_conn = connect_with_retry(host, port, sa_password, db_name)
    try:
        apply_tables(db_conn, dbo_dir)
        apply_procedures(db_conn, dbo_dir)
        seed_default_users(db_conn)
        seed_sample_catalog(db_conn)
        seed_sample_cube_model(db_conn)
    finally:
        db_conn.close()

    print("Database initialization completed successfully.")


if __name__ == "__main__":
    main()
