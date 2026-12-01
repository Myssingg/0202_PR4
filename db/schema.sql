-- ============================================================================
-- HelpDesk: Информационная система «Учёт заявок на ремонт оборудования»
-- Схема базы данных PostgreSQL 15+ (A1)
-- ============================================================================

DROP TABLE IF EXISTS comments CASCADE;
DROP TABLE IF EXISTS ticket_status_history CASCADE;
DROP TABLE IF EXISTS tickets CASCADE;
DROP TABLE IF EXISTS equipment CASCADE;
DROP TABLE IF EXISTS employees CASCADE;

-- 1. Справочник сотрудников
CREATE TABLE employees (
    id          SERIAL PRIMARY KEY,
    full_name   VARCHAR(150) NOT NULL CHECK (btrim(full_name) <> ''),
    position    VARCHAR(100) NOT NULL CHECK (btrim(position) <> ''),
    department  VARCHAR(100) NOT NULL CHECK (btrim(department) <> ''),
    is_deleted  BOOLEAN      NOT NULL DEFAULT FALSE
);

-- 2. Справочник оборудования
CREATE TABLE equipment (
    id                SERIAL PRIMARY KEY,
    inventory_number  VARCHAR(50)  NOT NULL UNIQUE CHECK (btrim(inventory_number) <> ''),
    name              VARCHAR(200) NOT NULL CHECK (btrim(name) <> ''),
    department        VARCHAR(100) NOT NULL CHECK (btrim(department) <> ''),
    is_deleted        BOOLEAN      NOT NULL DEFAULT FALSE
);

-- 3. Заявки на ремонт
CREATE TABLE tickets (
    id            SERIAL PRIMARY KEY,
    author_id     INTEGER      NOT NULL REFERENCES employees(id),
    equipment_id  INTEGER      NOT NULL REFERENCES equipment(id),
    assignee_id   INTEGER      NULL     REFERENCES employees(id),
    title         VARCHAR(200) NOT NULL CHECK (btrim(title) <> ''),
    description   TEXT         NOT NULL DEFAULT '' CHECK (length(description) <= 2000),
    priority      VARCHAR(20)  NOT NULL CHECK (priority IN ('Low', 'Normal', 'High', 'Critical')),
    status        VARCHAR(20)  NOT NULL DEFAULT 'New'
                               CHECK (status IN ('New', 'InProgress', 'Resolved', 'Closed', 'Cancelled')),
    created_at    TIMESTAMPTZ  NOT NULL DEFAULT now(),
    closed_at     TIMESTAMPTZ  NULL
);

-- 4. История переходов статусов заявок
CREATE TABLE ticket_status_history (
    id             SERIAL PRIMARY KEY,
    ticket_id      INTEGER     NOT NULL REFERENCES tickets(id) ON DELETE CASCADE,
    from_status    VARCHAR(20) NULL     CHECK (from_status IS NULL OR from_status IN ('New', 'InProgress', 'Resolved', 'Closed', 'Cancelled')),
    to_status      VARCHAR(20) NOT NULL CHECK (to_status IN ('New', 'InProgress', 'Resolved', 'Closed', 'Cancelled')),
    changed_at     TIMESTAMPTZ NOT NULL DEFAULT now(),
    changed_by_id  INTEGER     NULL     REFERENCES employees(id)
);

-- 5. Комментарии к заявкам
CREATE TABLE comments (
    id          SERIAL PRIMARY KEY,
    ticket_id   INTEGER     NOT NULL REFERENCES tickets(id) ON DELETE CASCADE,
    author_id   INTEGER     NOT NULL REFERENCES employees(id),
    body        TEXT        NOT NULL CHECK (btrim(body) <> '' AND length(body) <= 2000),
    created_at  TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- Индексы по полям поиска (требование A1)
CREATE INDEX idx_tickets_status      ON tickets(status);
CREATE INDEX idx_tickets_priority    ON tickets(priority);
CREATE INDEX idx_tickets_created_at  ON tickets(created_at);
CREATE INDEX idx_tickets_assignee_id ON tickets(assignee_id);
CREATE INDEX idx_history_ticket_id   ON ticket_status_history(ticket_id);
CREATE INDEX idx_comments_ticket_id  ON comments(ticket_id);
