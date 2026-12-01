-- ============================================================================
-- HelpDesk: Тестовый набор данных (seed.sql)
-- >= 2 сотрудников, >= 2 единиц оборудования, >= 1 заявка в каждом статусе,
-- плюс заявка #42 (Critical) для сценария отладки B2
-- ============================================================================

INSERT INTO employees (id, full_name, position, department, is_deleted) VALUES
    (1, 'Иванов Алексей Петрович',   'Инженер АСУ ТП',       'Отдел ИТ',        FALSE),
    (2, 'Смирнова Елена Викторовна', 'Специалист техподдержки', 'Отдел ИТ',     FALSE),
    (3, 'Петров Дмитрий Сергеевич',  'Оператор линии',       'Цех №1',          FALSE),
    (4, 'Козлова Мария Андреевна',   'Бухгалтер',            'Бухгалтерия',     FALSE);

SELECT setval(pg_get_serial_sequence('employees', 'id'), (SELECT MAX(id) FROM employees));

INSERT INTO equipment (id, inventory_number, name, department, is_deleted) VALUES
    (1, 'INV-001', 'Рабочая станция Dell OptiPlex 7090', 'Бухгалтерия', FALSE),
    (2, 'INV-002', 'МФУ HP LaserJet Pro M428fdn',        'Отдел ИТ',    FALSE),
    (3, 'INV-003', 'Сервер HPE ProLiant DL380 Gen10',    'Серверная',   FALSE),
    (4, 'INV-004', 'Термопринтер этикеток Zebra ZD421',  'Цех №1',      FALSE);

SELECT setval(pg_get_serial_sequence('equipment', 'id'), (SELECT MAX(id) FROM equipment));

-- Заявки во всех 5 статусах (New, InProgress, Resolved, Closed, Cancelled) + заявка id=42 (Critical)
INSERT INTO tickets (id, author_id, equipment_id, assignee_id, title, description, priority, status, created_at, closed_at) VALUES
    (1,  3, 4, NULL, 'Не печатает этикетки на Zebra ZD421',
         'После замены рулона этикеток принтер мигает красным индикатором.',
         'High',     'New',        now() - INTERVAL '2 hours',  NULL),

    (2,  4, 1, 2,    'Зависает ПК при выгрузке отчёта 1С',
         'Рабочая станция не отвечает 3–5 минут при формировании квартального отчёта.',
         'Normal',   'InProgress', now() - INTERVAL '6 hours',  NULL),

    (3,  3, 2, 1,    'Полосы при сканировании с автоподатчика',
         'На всех отсканированных документах видна вертикальная чёрная полоса.',
         'Low',      'Resolved',   now() - INTERVAL '30 hours', NULL),

    (4,  4, 1, 1,    'Замена блока питания рабочей станции',
         'ПК не включался, выполнена замена БП 500W, проведено тестирование.',
         'Normal',   'Closed',     now() - INTERVAL '72 hours', now() - INTERVAL '48 hours'),

    (5,  3, 4, NULL, 'Дубликат заявки на настройку печати',
         'Создана по ошибке повторно, проблема решается в рамках заявки #1.',
         'Low',      'Cancelled',  now() - INTERVAL '5 hours',  now() - INTERVAL '4 hours'),

    (42, 1, 3, 2,    'Аварийная остановка RAID-контроллера на сервере',
         'Сервер HPE ProLiant выдал предупреждение о деградации массива RAID 10. Требуется срочная диагностика.',
         'Critical', 'InProgress', now() - INTERVAL '5 hours',  NULL);

SELECT setval(pg_get_serial_sequence('tickets', 'id'), (SELECT MAX(id) FROM tickets));

-- История статусов (включая подробную историю для заявок #2, #3, #4, #5, #42)
INSERT INTO ticket_status_history (ticket_id, from_status, to_status, changed_at, changed_by_id) VALUES
    (1,  NULL,         'New',        now() - INTERVAL '2 hours',  3),
    (2,  NULL,         'New',        now() - INTERVAL '6 hours',  4),
    (2,  'New',        'InProgress', now() - INTERVAL '5 hours',  2),
    (3,  NULL,         'New',        now() - INTERVAL '30 hours', 3),
    (3,  'New',        'InProgress', now() - INTERVAL '28 hours', 1),
    (3,  'InProgress', 'Resolved',   now() - INTERVAL '10 hours', 1),
    (4,  NULL,         'New',        now() - INTERVAL '72 hours', 4),
    (4,  'New',        'InProgress', now() - INTERVAL '70 hours', 1),
    (4,  'InProgress', 'Resolved',   now() - INTERVAL '52 hours', 1),
    (4,  'Resolved',   'Closed',     now() - INTERVAL '48 hours', 4),
    (5,  NULL,         'New',        now() - INTERVAL '5 hours',  3),
    (5,  'New',        'Cancelled',  now() - INTERVAL '4 hours',  3),
    (42, NULL,         'New',        now() - INTERVAL '5 hours',  1),
    (42, 'New',        'InProgress', now() - INTERVAL '4 hours 30 minutes', 2);

-- Комментарии
INSERT INTO comments (ticket_id, author_id, body, created_at) VALUES
    (2,  2, 'Подключилась удалённо, проверяю журнал событий Windows и загрузку диска.', now() - INTERVAL '4 hours'),
    (42, 2, 'Выполняется резервное копирование критических томов перед заменой диска.', now() - INTERVAL '3 hours');
