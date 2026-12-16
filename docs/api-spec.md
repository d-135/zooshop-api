# Спецификация REST API — АС «ZooShop AS»

## 1. Общие сведения об API

| Параметр | Значение |
| :--- | :--- |
| **Наименование системы** | Автоматизированная система розничной торговли зоотоварами «ZooShop AS» |
| **Базовый URL / Формат** | `/api`; `application/json` (ошибки — `application/problem+json`) |
| **Схема авторизации** | JWT Bearer (заголовок `Authorization: Bearer <token>`) |
| **Роли пользователей** | `Admin` (Администратор), `Seller` (Продавец), `Storekeeper` (Кладовщик) |
| **Обоснование исключений** | Для `audit_logs` разрешён только `GET` (журнал изменений формируется триггерами БД, изменение и удаление записей запрещено для сохранения целостности аудита). Для `receipts`, `receipt_items` и `transactions` запрещены `PUT` и `DELETE` (фискальные чеки и проведённые оплаты не редактируются и не удаляются задним числом). Для `order_request` запрещено `DELETE` (история заявок на поставку сохраняется, отмена выполняется сменой статуса). |

---

## Таблица А.1 — Реестр эндпоинтов API

| № | Группа | Метод | URL | Назначение | Роль | Коды |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | Auth | `POST` | `/api/auth/login` | Вход в систему и выдача JWT-токена | Все | 200, 400, 401 |
| 2 | CRUD (Категории) | `GET` | `/api/categories` | Список категорий товаров (поиск, пагинация) | Все авт. | 200, 401 |
| 3 | CRUD (Категории) | `GET` | `/api/categories/{id}` | Получение категории по ID | Все авт. | 200, 401, 404 |
| 4 | CRUD (Категории) | `POST` | `/api/categories` | Создание новой категории | Admin | 201, 400, 401, 403, 409 |
| 5 | CRUD (Категории) | `PUT` | `/api/categories/{id}` | Обновление данных категории | Admin | 200, 400, 401, 403, 404, 409 |
| 6 | CRUD (Категории) | `DELETE` | `/api/categories/{id}` | Удаление категории | Admin | 204, 401, 403, 404, 409 |
| 7 | CRUD (Товары) | `GET` | `/api/products` | Каталог товаров (поиск по названию/штрих-коду, фильтр по категории, пагинация) | Все авт. | 200, 401 |
| 8 | CRUD (Товары) | `GET` | `/api/products/{id}` | Карточка товара по ID | Все авт. | 200, 401, 404 |
| 9 | CRUD (Товары) | `POST` | `/api/products` | Добавление нового товара в каталог | Admin | 201, 400, 401, 403, 409 |
| 10 | CRUD (Товары) | `PUT` | `/api/products/{id}` | Изменение наименования, категории или цены товара | Admin | 200, 400, 401, 403, 404, 409 |
| 11 | CRUD (Товары) | `DELETE` | `/api/products/{id}` | Удаление товара (если не участвовал в чеках) | Admin | 204, 401, 403, 404, 409 |
| 12 | CRUD (Сотрудники) | `GET` | `/api/employees` | Список сотрудников магазина | Admin | 200, 401, 403 |
| 13 | CRUD (Сотрудники) | `GET` | `/api/employees/{id}` | Карточка сотрудника по ID | Admin | 200, 401, 403, 404 |
| 14 | CRUD (Сотрудники) | `POST` | `/api/employees` | Регистрация нового сотрудника | Admin | 201, 400, 401, 403, 409 |
| 15 | CRUD (Сотрудники) | `PUT` | `/api/employees/{id}` | Изменение ФИО или роли сотрудника | Admin | 200, 400, 401, 403, 404 |
| 16 | CRUD (Сотрудники) | `DELETE` | `/api/employees/{id}` | Удаление учётной записи сотрудника | Admin | 204, 401, 403, 404, 409 |
| 17 | CRUD (Чеки) | `GET` | `/api/receipts` | Реестр чеков (фильтр по дате, продавцу, пагинация) | Admin, Seller | 200, 401, 403 |
| 18 | CRUD (Чеки) | `GET` | `/api/receipts/{id}` | Детальный чек с позициями и транзакцией оплаты | Admin, Seller | 200, 401, 403, 404 |
| 19 | Бизнес (Продажа) | `POST` | `/api/receipts` | Оформление продажи: создание чека, позиций и оплаты (BPMN) | Seller, Admin | 201, 400, 401, 403, 404, 409 |
| 20 | CRUD (Поставки) | `GET` | `/api/order-requests` | Список заявок на поставку (фильтр по статусу) | Admin, Storekeeper, Seller | 200, 401 |
| 21 | CRUD (Поставки) | `GET` | `/api/order-requests/{id}` | Карточка заявки на поставку по ID | Admin, Storekeeper, Seller | 200, 401, 404 |
| 22 | Бизнес (Поставки) | `POST` | `/api/order-requests` | Создание заявки на поставку отсутствующего товара (BPMN) | Storekeeper, Seller, Admin | 201, 400, 401, 404 |
| 23 | Бизнес (Поставки) | `POST` | `/api/order-requests/{id}/receive` | Подтверждение поступления товара на склад (BPMN) | Storekeeper, Admin | 200, 400, 401, 403, 404, 409 |
| 24 | Журнал | `GET` | `/api/audit-logs` | Просмотр журнала изменений данных (только чтение) | Admin | 200, 401, 403 |
| 25 | Отчёт 1 | `GET` | `/api/reports/category-prices` | Средняя (`AVG`) и максимальная (`MAX`) цена по категориям | Admin | 200, 401, 403 |
| 26 | Отчёт 2 | `GET` | `/api/reports/employee-sales` | Выручка (`SUM`) и число чеков (`COUNT`) по продавцам за период | Admin | 200, 400, 401, 403 |
| 27 | Отчёт 3 | `GET` | `/api/reports/payment-methods` | Оборот (`SUM`) и число операций (`COUNT`) по способам оплаты | Admin | 200, 400, 401, 403 |
| 28 | Отчёт 4 | `GET` | `/api/reports/supply-summary` | Сводка заявок на поставку (`COUNT`, `SUM`, `MAX`) по статусам | Admin, Storekeeper | 200, 401, 403 |

---

## 2. Описание контрактов эндпоинтов (DTO)

### 2.1 Авторизация

#### `POST /api/auth/login` — Авторизация пользователя (Роли: Все)
* **Параметры:** нет.
* **Поля запроса:**
  * `login` (string, обязательно, 3–50 симв.) — логин сотрудника;
  * `password` (string, обязательно, 4–45 симв.) — пароль сотрудника.
* **Пример Request JSON:**
```json
{
  "login": "lazurenko_ds",
  "password": "pass1234"
}
```
* **Пример Response 200:**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "employeeId": 1,
  "fullName": "Лазуренко Дмитрий Сергеевич",
  "role": "Admin"
}
```
* **Возможные ошибки:** `400` (пустые поля), `401` (неверный логин или пароль).

---

### 2.2 Категории товаров (`categories`)

#### `GET /api/categories` — Получение списка категорий (Роли: Admin, Seller, Storekeeper)
* **Параметры:** query: `search` (string?, поиск по названию), `page` (int, по умолч. `1`), `pageSize` (int, по умолч. `20`, 1..100).
* **Пример Response 200:**
```json
{
  "items": [
    {
      "categoryId": 1,
      "categoryName": "Корма для кошек",
      "description": "Сухие и влажные корма для кошек всех пород"
    }
  ],
  "totalCount": 10,
  "page": 1,
  "pageSize": 20
}
```
* **Возможные ошибки:** `401` (нет или невалидный токен).

#### `GET /api/categories/{id}` — Получение категории по ID (Роли: Admin, Seller, Storekeeper)
* **Параметры:** path: `{id: int}` (> 0).
* **Пример Response 200:**
```json
{
  "categoryId": 1,
  "categoryName": "Корма для кошек",
  "description": "Сухие и влажные корма для кошек всех пород"
}
```
* **Возможные ошибки:** `401` (нет токена), `404` (категория не найдена).

#### `POST /api/categories` — Создание категории (Роль: Admin)
* **Поля запроса:**
  * `categoryName` (string, обязательно, 2–100 симв.) — уникальное название категории;
  * `description` (string, необязательно, до 255 симв.) — описание категории.
* **Пример Request JSON:**
```json
{
  "categoryName": "Переноски и сумки",
  "description": "Пластиковые боксы и сумки для транспортировки животных"
}
```
* **Пример Response 201:**
```json
{
  "categoryId": 11,
  "categoryName": "Переноски и сумки",
  "description": "Пластиковые боксы и сумки для транспортировки животных"
}
```
* **Возможные ошибки:** `400` (ошибка валидации), `401` (нет токена), `403` (доступ запрещён для роли), `409` (категория с таким названием уже существует).

#### `PUT /api/categories/{id}` — Обновление категории (Роль: Admin)
* **Параметры:** path: `{id: int}`.
* **Поля запроса:**
  * `categoryName` (string, обязательно, 2–100 симв.) — название категории;
  * `description` (string, необязательно, до 255 симв.) — описание категории.
* **Пример Request JSON:**
```json
{
  "categoryName": "Наполнители и лотки",
  "description": "Древесные и силикагелевые наполнители для кошачьего туалета"
}
```
* **Пример Response 200:**
```json
{
  "categoryId": 3,
  "categoryName": "Наполнители и лотки",
  "description": "Древесные и силикагелевые наполнители для кошачьего туалета"
}
```
* **Возможные ошибки:** `400` (валидация), `401` (нет токена), `403` (чужая роль), `404` (не найдено), `409` (дубликат `categoryName`).

#### `DELETE /api/categories/{id}` — Удаление категории (Роль: Admin)
* **Параметры:** path: `{id: int}`.
* **Пример Response 204:** тело ответа отсутствует.
* **Возможные ошибки:** `401` (нет токена), `403` (чужая роль), `404` (не найдено), `409` (нельзя удалить категорию, к которой привязаны товары).

---

### 2.3 Товары (`products`)

#### `GET /api/products` — Список товаров (Роли: Admin, Seller, Storekeeper)
* **Параметры:** query: `search` (string?, поиск по `name` или `barcode`), `categoryId` (int?, фильтр по категории), `sortBy` (string?, `name` | `price`), `page` (int, `1`), `pageSize` (int, `20`).
* **Пример Response 200:**
```json
{
  "items": [
    {
      "productId": 1,
      "categoryId": 1,
      "categoryName": "Корма для кошек",
      "barcode": "4601001000011",
      "name": "Корм Royal Canin Sterilised 2 кг",
      "price": 1850.00
    }
  ],
  "totalCount": 10,
  "page": 1,
  "pageSize": 20
}
```
* **Возможные ошибки:** `401` (нет токена).

#### `GET /api/products/{id}` — Карточка товара по ID (Роли: Admin, Seller, Storekeeper)
* **Параметры:** path: `{id: int}`.
* **Пример Response 200:**
```json
{
  "productId": 1,
  "categoryId": 1,
  "categoryName": "Корма для кошек",
  "barcode": "4601001000011",
  "name": "Корм Royal Canin Sterilised 2 кг",
  "price": 1850.00
}
```
* **Возможные ошибки:** `401` (нет токена), `404` (товар не найден).

#### `POST /api/products` — Добавление товара (Роль: Admin)
* **Поля запроса:**
  * `categoryId` (int, обязательно, > 0) — ID существующей категории;
  * `barcode` (string, обязательно, 8–50 симв.) — уникальный штрих-код;
  * `name` (string, обязательно, 2–150 симв.) — наименование товара;
  * `price` (decimal, обязательно, > 0) — розничная цена.
* **Пример Request JSON:**
```json
{
  "categoryId": 1,
  "barcode": "4601001000110",
  "name": "Корм Pro Plan для кошек с лососем 1.5 кг",
  "price": 1490.00
}
```
* **Пример Response 201:**
```json
{
  "productId": 11,
  "categoryId": 1,
  "barcode": "4601001000110",
  "name": "Корм Pro Plan для кошек с лососем 1.5 кг",
  "price": 1490.00
}
```
* **Возможные ошибки:** `400` (некорректная цена или несуществующий `categoryId`), `401` (нет токена), `403` (чужая роль), `409` (дубликат штрих-кода `barcode`).

#### `PUT /api/products/{id}` — Обновление товара (Роль: Admin)
* **Параметры:** path: `{id: int}`.
* **Поля запроса:** `categoryId` (int, обяз.), `barcode` (string, обяз.), `name` (string, обяз.), `price` (decimal, обяз., > 0).
* **Пример Request JSON:**
```json
{
  "categoryId": 1,
  "barcode": "4601001000011",
  "name": "Корм Royal Canin Sterilised 2 кг",
  "price": 1950.00
}
```
* **Пример Response 200:**
```json
{
  "productId": 1,
  "categoryId": 1,
  "barcode": "4601001000011",
  "name": "Корм Royal Canin Sterilised 2 кг",
  "price": 1950.00
}
```
* **Возможные ошибки:** `400` (ошибка валидации), `401` (нет токена), `403` (чужая роль), `404` (товар не найден), `409` (конфликт штрих-кода).

#### `DELETE /api/products/{id}` — Удаление товара (Роль: Admin)
* **Параметры:** path: `{id: int}`.
* **Пример Response 204:** тело ответа отсутствует.
* **Возможные ошибки:** `401` (нет токена), `403` (чужая роль), `404` (не найдено), `409` (товар присутствует в чеках или заявках на поставку).

---

### 2.4 Сотрудники (`employees`)

#### `GET /api/employees` — Список сотрудников (Роль: Admin)
* **Параметры:** query: `role` (string?, фильтр по должности), `page` (int, `1`), `pageSize` (int, `20`).
* **Пример Response 200:**
```json
{
  "items": [
    {
      "employeeId": 1,
      "login": "lazurenko_ds",
      "fullName": "Лазуренко Дмитрий Сергеевич",
      "roleName": "Администратор"
    }
  ],
  "totalCount": 10,
  "page": 1,
  "pageSize": 20
}
```
* **Возможные ошибки:** `401` (нет токена), `403` (чужая роль).

#### `GET /api/employees/{id}` — Карточка сотрудника по ID (Роль: Admin)
* **Параметры:** path: `{id: int}`.
* **Пример Response 200:**
```json
{
  "employeeId": 2,
  "login": "ivanova_av",
  "fullName": "Иванова Анна Викторовна",
  "roleName": "Продавец"
}
```
* **Возможные ошибки:** `401` (нет токена), `403` (чужая роль), `404` (сотрудник не найден).

#### `POST /api/employees` — Регистрация сотрудника (Роль: Admin)
* **Поля запроса:**
  * `login` (string, обязательно, 3–50 симв.) — уникальный логин;
  * `password` (string, обязательно, 6–45 симв.) — пароль (в ответе не возвращается);
  * `fullName` (string, обязательно, 5–150 симв.) — ФИО сотрудника;
  * `roleName` (string, обязательно) — строго одно из значений: `"Продавец"`, `"Администратор"`, `"Кладовщик"`.
* **Пример Request JSON:**
```json
{
  "login": "volkov_aa",
  "password": "StrongPassword123",
  "fullName": "Волков Алексей Андреевич",
  "roleName": "Продавец"
}
```
* **Пример Response 201:**
```json
{
  "employeeId": 11,
  "login": "volkov_aa",
  "fullName": "Волков Алексей Андреевич",
  "roleName": "Продавец"
}
```
* **Возможные ошибки:** `400` (недопустимая роль или слабый пароль), `401` (нет токена), `403` (чужая роль), `409` (логин уже занят).

#### `PUT /api/employees/{id}` — Обновление данных сотрудника (Роль: Admin)
* **Параметры:** path: `{id: int}`.
* **Поля запроса:** `fullName` (string, обяз.), `roleName` (string, обяз.: `"Продавец"` | `"Администратор"` | `"Кладовщик"`).
* **Пример Request JSON:**
```json
{
  "fullName": "Иванова Анна Викторовна",
  "roleName": "Администратор"
}
```
* **Пример Response 200:**
```json
{
  "employeeId": 2,
  "login": "ivanova_av",
  "fullName": "Иванова Анна Викторовна",
  "roleName": "Администратор"
}
```
* **Возможные ошибки:** `400` (валидация), `401` (нет токена), `403` (чужая роль), `404` (сотрудник не найден).

#### `DELETE /api/employees/{id}` — Удаление сотрудника (Роль: Admin)
* **Параметры:** path: `{id: int}`.
* **Пример Response 204:** тело ответа отсутствует.
* **Возможные ошибки:** `401` (нет токена), `403` (чужая роль), `404` (не найдено), `409` (сотрудник связан с чеками или заявками).

---

### 2.5 Чеки, позиции и оплата (`receipts`, `receipt_items`, `transactions`)

#### `GET /api/receipts` — Список чеков (Роли: Admin, Seller)
* **Параметры:** query: `from` (date?, дата с), `to` (date?, дата по), `employeeId` (int?, фильтр по продавцу), `page` (int, `1`), `pageSize` (int, `20`).
* **Пример Response 200:**
```json
{
  "items": [
    {
      "receiptId": 1,
      "receiptNumber": "CHK-2026-0001",
      "employeeId": 2,
      "employeeName": "Иванова Анна Викторовна",
      "createdAt": "2026-11-20T10:15:00",
      "totalAmount": 2500.00,
      "paymentMethod": "Карта"
    }
  ],
  "totalCount": 10,
  "page": 1,
  "pageSize": 20
}
```
* **Возможные ошибки:** `401` (нет токена), `403` (роль Storekeeper).

#### `GET /api/receipts/{id}` — Детализация чека (Роли: Admin, Seller)
* **Параметры:** path: `{id: int}`.
* **Пример Response 200:**
```json
{
  "receiptId": 1,
  "receiptNumber": "CHK-2026-0001",
  "employeeId": 2,
  "createdAt": "2026-11-20T10:15:00",
  "totalAmount": 2500.00,
  "items": [
    {
      "itemId": 1,
      "productId": 1,
      "productName": "Корм Royal Canin Sterilised 2 кг",
      "quantity": 1,
      "price": 1850.00
    },
    {
      "itemId": 2,
      "productId": 3,
      "productName": "Наполнитель силикагелевый Сибирская Кошка 5л",
      "quantity": 1,
      "price": 650.00
    }
  ],
  "transaction": {
    "transactionId": 1,
    "paymentMethod": "Карта",
    "amountPaid": 2500.00
  }
}
```
* **Возможные ошибки:** `401` (нет токена), `403` (чужая роль), `404` (чек не найден).

#### `POST /api/receipts` — Бизнес-операция: Оформление продажи и оплаты по BPMN (Роли: Seller, Admin)
* **Назначение:** атомарно создаёт чек (`receipts`), позиции чека (`receipt_items`), автоматически рассчитывает `totalAmount` по ценам из `products` и фиксирует транзакцию оплаты (`transactions`).
* **Поля запроса:**
  * `employeeId` (int, обязательно, > 0) — ID продавца;
  * `paymentMethod` (string, обязательно) — `"Карта"` или `"Наличные"`;
  * `amountPaid` (decimal, обязательно, > 0) — внесённая сумма (должна быть `>= totalAmount`);
  * `items` (array, обязательно, минимум 1 элемент):
    * `productId` (int, обязательно, > 0) — ID товара;
    * `quantity` (int, обязательно, >= 1) — количество единиц.
* **Пример Request JSON:**
```json
{
  "employeeId": 2,
  "paymentMethod": "Наличные",
  "amountPaid": 1000.00,
  "items": [
    {
      "productId": 3,
      "quantity": 1
    },
    {
      "productId": 4,
      "quantity": 1
    }
  ]
}
```
* **Пример Response 201:**
```json
{
  "receiptId": 11,
  "receiptNumber": "CHK-2026-0011",
  "employeeId": 2,
  "createdAt": "2026-12-15T11:30:00",
  "totalAmount": 830.00,
  "paymentMethod": "Наличные",
  "amountPaid": 1000.00,
  "changeGiven": 170.00
}
```
* **Возможные ошибки:** `400` (пустой список товаров или неверный способ оплаты), `401` (нет токена), `403` (роль Storekeeper), `404` (товар или сотрудник не найден), `409` (внесённой суммы `amountPaid` недостаточно для оплаты чека).

---

### 2.6 Заявки на поставку (`order_request`)

#### `GET /api/order-requests` — Список заявок на поставку (Роли: Admin, Storekeeper, Seller)
* **Параметры:** query: `status` (string?, фильтр по статусу: `"Ожидание поставки"` | `"Поступил на склад"`), `page` (int, `1`), `pageSize` (int, `20`).
* **Пример Response 200:**
```json
{
  "items": [
    {
      "orderId": 1,
      "productId": 8,
      "productName": "Корм Little One для хомяков 400г",
      "employeeId": 3,
      "requestedQuantity": 20,
      "createdAt": "2026-11-20T12:00:00",
      "status": "Ожидание поставки"
    }
  ],
  "totalCount": 10,
  "page": 1,
  "pageSize": 20
}
```
* **Возможные ошибки:** `401` (нет токена).

#### `GET /api/order-requests/{id}` — Карточка заявки по ID (Роли: Admin, Storekeeper, Seller)
* **Параметры:** path: `{id: int}`.
* **Пример Response 200:**
```json
{
  "orderId": 1,
  "productId": 8,
  "productName": "Корм Little One для хомяков 400г",
  "employeeId": 3,
  "requestedQuantity": 20,
  "createdAt": "2026-11-20T12:00:00",
  "status": "Ожидание поставки"
}
```
* **Возможные ошибки:** `401` (нет токена), `404` (заявка не найдена).

#### `POST /api/order-requests` — Бизнес-операция: Формирование заявки на поставку по BPMN (Роли: Storekeeper, Seller, Admin)
* **Назначение:** вызывается по ветке BPMN *«Товар в наличии? -> Нет»* для заказа отсутствующего товара у поставщика.
* **Поля запроса:**
  * `productId` (int, обязательно, > 0) — ID товара;
  * `employeeId` (int, обязательно, > 0) — ID сотрудника, оформившего заявку;
  * `requestedQuantity` (int, обязательно, >= 1) — заказываемое количество.
* **Пример Request JSON:**
```json
{
  "productId": 8,
  "employeeId": 3,
  "requestedQuantity": 25
}
```
* **Пример Response 201:**
```json
{
  "orderId": 11,
  "productId": 8,
  "employeeId": 3,
  "requestedQuantity": 25,
  "createdAt": "2026-12-15T11:45:00",
  "status": "Ожидание поставки"
}
```
* **Возможные ошибки:** `400` (`requestedQuantity <= 0`), `401` (нет токена), `404` (товар или сотрудник не найден).

#### `POST /api/order-requests/{id}/receive` — Бизнес-операция: Подтверждение поступления товара по BPMN (Роли: Storekeeper, Admin)
* **Назначение:** закрывает ожидание поставки и переводит статус заявки в `"Поступил на склад"`.
* **Параметры:** path: `{id: int}`.
* **Поля запроса:** тело запроса пустое (`{}`).
* **Пример Response 200:**
```json
{
  "orderId": 1,
  "productId": 8,
  "requestedQuantity": 20,
  "status": "Поступил на склад"
}
```
* **Возможные ошибки:** `401` (нет токена), `403` (роль Seller), `404` (заявка не найдена), `409` (заявка уже имеет статус `"Поступил на склад"`).

---

### 2.7 Журнал изменений (`audit_logs`)

#### `GET /api/audit-logs` — Просмотр журнала истории изменений (Роль: Admin)
* **Параметры:** query: `tableName` (string?, фильтр по таблице), `actionType` (string?, `INSERT` | `UPDATE` | `DELETE`), `page` (int, `1`), `pageSize` (int, `20`).
* **Пример Response 200:**
```json
{
  "items": [
    {
      "logId": 1,
      "tableName": "products",
      "actionType": "INSERT",
      "recordId": 1,
      "actionTime": "2026-11-20T10:00:00",
      "details": "Добавлен товар: Корм Royal Canin Sterilised 2 кг (цена: 1850.00 руб.)"
    }
  ],
  "totalCount": 40,
  "page": 1,
  "pageSize": 20
}
```
* **Возможные ошибки:** `401` (нет токена), `403` (доступ только для Admin).

---

### 2.8 Аналитические отчёты (`reports`)

#### `GET /api/reports/category-prices` — Отчёт 1: Средняя и максимальная цена по категориям (Роль: Admin)
* **Агрегация:** `AVG(price)`, `MAX(price)`, `COUNT(product_id)` с группировкой по `categories`.
* **Параметры:** query: `minAvgPrice` (decimal?, опциональный фильтр по минимальной средней цене).
* **Пример Response 200:**
```json
[
  {
    "categoryId": 2,
    "categoryName": "Корма для собак",
    "productsCount": 1,
    "averagePrice": 2400.00,
    "maxPrice": 2400.00
  },
  {
    "categoryId": 1,
    "categoryName": "Корма для кошек",
    "productsCount": 1,
    "averagePrice": 1850.00,
    "maxPrice": 1850.00
  }
]
```
* **Возможные ошибки:** `401` (нет токена), `403` (чужая роль).

#### `GET /api/reports/employee-sales` — Отчёт 2: Выручка и количество чеков по продавцам за период (Роль: Admin)
* **Агрегация:** `COUNT(receipt_id)`, `SUM(total_amount)` с группировкой по `employees` и фильтрацией по датам.
* **Параметры:** query: `from` (date, обязательно, формат `YYYY-MM-DD`), `to` (date, обязательно, формат `YYYY-MM-DD`).
* **Пример Response 200:**
```json
[
  {
    "employeeId": 4,
    "fullName": "Смирнова Елена Константиновна",
    "receiptsCount": 2,
    "totalRevenue": 5220.00
  },
  {
    "employeeId": 2,
    "fullName": "Иванова Анна Викторовна",
    "receiptsCount": 3,
    "totalRevenue": 3510.00
  }
]
```
* **Возможные ошибки:** `400` (не указаны даты или `from > to`), `401` (нет токена), `403` (чужая роль).

#### `GET /api/reports/payment-methods` — Отчёт 3: Статистика по способам оплаты за период (Роль: Admin)
* **Агрегация:** `COUNT(transaction_id)`, `SUM(amount_paid)` с группировкой по `payment_method`.
* **Параметры:** query: `from` (date?, необязательно), `to` (date?, необязательно).
* **Пример Response 200:**
```json
[
  {
    "paymentMethod": "Карта",
    "transactionsCount": 6,
    "totalAmount": 8890.00
  },
  {
    "paymentMethod": "Наличные",
    "transactionsCount": 4,
    "totalAmount": 3960.00
  }
]
```
* **Возможные ошибки:** `400` (`from > to`), `401` (нет токена), `403` (чужая роль).

#### `GET /api/reports/supply-summary` — Отчёт 4: Сводка заявок на поставку по статусам (Роль: Admin, Storekeeper)
* **Агрегация:** `COUNT(order_id)`, `SUM(requested_quantity)`, `MAX(requested_quantity)` с группировкой по `status`.
* **Параметры:** query: `status` (string?, опциональный фильтр по статусу).
* **Пример Response 200:**
```json
[
  {
    "status": "Поступил на склад",
    "ordersCount": 6,
    "totalRequestedQuantity": 133,
    "maxBatchQuantity": 50
  },
  {
    "status": "Ожидание поставки",
    "ordersCount": 4,
    "totalRequestedQuantity": 57,
    "maxBatchQuantity": 20
  }
]
```
* **Возможные ошибки:** `401` (нет токена), `403` (роль Seller).
