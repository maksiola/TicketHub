# TicketHub: backend

C#, .NET 10, ASP.NET Core. Bez konfiguracji działa lokalnie, bez konta AWS i bez kosztów.

## Uruchomienie

**Visual Studio:** otwórz `TicketHub.sln`, ustaw `TicketHub.Api` jako projekt startowy i wciśnij F5.

**Terminal**, w folderze projektu:

```powershell
dotnet run --project TicketHub.Api
```

Potem otwórz http://localhost:5080/swagger. Możesz tam wyklikać każdy adres, także zakup.
Baza (plik `tickethub.db`) i trzy przykładowe wydarzenia tworzą się same.
Pierwsze uruchomienie pobiera pakiety z internetu.

Testy: `dotnet test`

## W jakiej kolejności czytać

W folderze `TicketHub.Api`:

1. `Models/Event.cs`, `Models/Order.cs`: jakie mamy dane
2. `Services/OrderService.cs`: **zakup biletu, najważniejszy plik**
3. `Repositories/EventRepository.cs`: jak pilnujemy liczby miejsc
4. `Repositories/TicketRegistry.cs`: zapis biletu do DynamoDB
5. `Controllers/`: adresy HTTP; panel to `AdminEventController.cs` i `Services/EventAdminService.cs`
6. `Data/DatabaseConfig.cs`: główna baza i replika
7. `Program.cs`: jak to wszystko jest połączone

Na koniec `TicketHub.Lambda`: sprawdzanie biletu i e-mail do organizatora.

## Co się dzieje po kliknięciu „Kup”

```
frontend -> ALB -> OrderController -> OrderService
                                        |- EventRepository  (RDS: miejsca - 1)
                                        |- OrderRepository  (RDS: zamówienie)
                                        '- TicketRegistry   (DynamoDB: bilet)
                                                 |
                     DynamoDB Streams -> SaleNotificationHandler -> SNS -> e-mail

wejście: API Gateway -> TicketCheckHandler -> DynamoDB
```

## Kupujący (bez logowania)

| Zapytanie | Co robi |
|---|---|
| `GET /events` | lista wydarzeń |
| `POST /orders` | rezerwacja: `{"eventId": 1, "email": "..."}`, zwraca kod biletu |
| `GET /orders/{kod}` | zakładka „Sprawdź bilet”: wydarzenie, data, miejsce, status |

Nie ma kont użytkowników. Kupujący podaje e-mail, a dostaje kod, np. `TH-7K4MP-92QXA`.
Wiadomość do kupującego jest na niby: komunikat pokazuje tylko frontend.

Statusy liczą się same z daty wydarzenia, nie ma ich w bazie:

- bilet: `Active` (ważny), `Used` (ktoś wszedł), `Terminated` (niewykorzystany, po wydarzeniu)
- wydarzenie: `Active` albo `Terminated` (nie można już kupić biletu)

Bilet jest ważny do 12 godzin po rozpoczęciu wydarzenia (`TicketValidity` w `Models/Event.cs`).

Bilet sprawdza się na dwa sposoby:

- `GET /orders/{kod}` (API): dla kupującego, tylko odczyt, można sprawdzać wiele razy.
- `POST /check` (Lambda): dla obsługi przy wejściu, **oznacza bilet jako użyty**.

## Panel administratora

| Zapytanie | Co robi |
|---|---|
| `GET /admin/events` | lista z liczbą miejsc i sprzedanych biletów |
| `POST /admin/events` | dodaje wydarzenie |
| `PUT /admin/events/{id}` | zmienia wydarzenie (trzeba podać wszystkie pola) |
| `DELETE /admin/events/{id}` | usuwa wydarzenie, jeśli nie sprzedano biletów |

Każde wymaga nagłówka `X-Admin-Key`. Lokalnie klucz to `lokalny-klucz`
(`appsettings.Development.json`). W Swaggerze wpisz go po kliknięciu „Authorize”.

W polu `seats` podaje się **wszystkie** miejsca, a wolne liczy backend. Dzięki temu zapis
formularza nie skasuje zakupów zrobionych w międzyczasie.

Panel musi wysyłać zmiany do API (przez ALB), bo Read Replica jest tylko do odczytu.

## Ustawienia na AWS

Zmienne na EC2 (ustawia je user data). Zastępują wartości z `appsettings.json`:

| Zmienna | Przykład |
|---|---|
| `Database__Primary` | `Host=adres-rds;Database=tickethub;Username=user;Password=...` |
| `Database__Replica` | to samo z adresem repliki |
| `PostersDirectory` | `/mnt/efs/posters` |
| `TicketsTable` | `tickets` |
| `AwsRegion` | `eu-central-1` |
| `FrontendOrigin` | adres strony na S3 |
| `AdminKey` | długi, losowy klucz (pusty = panel zamknięty) |
| `ASPNETCORE_URLS` | `http://0.0.0.0:8080` |

- Paczka na serwer: `dotnet publish TicketHub.Api -c Release -r linux-x64 --self-contained`.
  Zawiera cały .NET, więc wystarczy ją umieścić w AMI.
- Tabele i przykładowe dane: uruchom program raz, na jednym serwerze, z parametrem `--seed`.
- Health check w ALB: `/health`.
- Tabela DynamoDB: klucz `order_number` (String), Streams z widokiem `NEW_IMAGE`.

Lambdy (jeden projekt, dwie funkcje):

| Funkcja | Handler | Zmienna |
|---|---|---|
| sprawdzanie biletu | `TicketHub.Lambda::TicketHub.Lambda.TicketCheckHandler::HandleAsync` | `TICKETS_TABLE` |
| e-mail | `TicketHub.Lambda::TicketHub.Lambda.SaleNotificationHandler::HandleAsync` | `SNS_TOPIC_ARN` |

| Kto | Uprawnienia w roli IAM |
|---|---|
| EC2 | `dynamodb:PutItem`, `dynamodb:GetItem` |
| Lambda: bilet | `dynamodb:UpdateItem`, `dynamodb:GetItem` |
| Lambda: e-mail | odczyt streamu tabeli, `sns:Publish` |

Obie Lambdy potrzebują też zapisu logów (`AWSLambdaBasicExecutionRole`).

Sprawdzanie biletu przyjmuje `POST /check` z treścią `{"orderNumber": "...", "eventId": 1}`.
Ten adres trzeba zabezpieczyć w API Gateway, bo sprawdzenie od razu oznacza bilet jako użyty.

Haseł i kluczy AWS nie wpisuj do kodu ani do `appsettings.json`.
