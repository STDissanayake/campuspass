# CampusPass

Campus event ticketing built as four microservices: Identity, Event, Booking, and Notification and Reports.

![CI](https://github.com/STDissanayake/campuspass/actions/workflows/ci.yml/badge.svg)

## Status
| Service | State |
|---|---|
| Identity | Done (Sprint 1) |
| Event | Sprint 2 |
| Booking | Sprint 2 |
| Notification and Reports | Sprint 3 |
| Frontend (React), Gateway | Sprint 2 |
| Kafka events, CI/CD to Azure, monitoring | Sprint 3 |

## Run it locally
You need Docker Desktop. For development outside Docker you also need the .NET 8 SDK.

```bash
cp .env.example .env        # optional, everything has a dev default
docker compose up -d --build
```

| What | URL |
|---|---|
| Identity API + Swagger | http://localhost:5001/swagger |
| Event API + Swagger | http://localhost:5002/swagger |
| Booking API + Swagger | http://localhost:5003/swagger |
| Kafka UI | http://localhost:8090 |

A seeded admin exists: `admin@campuspass.local` / `Admin#12345` (change it in `.env`).

### Try the Identity API
1. `POST /api/auth/register` with `{ "email": "sam@campus.lk", "fullName": "Sam", "password": "Password123" }`
2. Copy the `token`, click **Authorize** in Swagger, paste it.
3. `GET /api/users/me` returns your profile.
4. Log in as the admin, then `PUT /api/users/{id}/role` with `{ "role": "Organizer" }`.

### Run the tests
```bash
dotnet test CampusPass.sln
```

### Run the Identity API without Docker
```bash
docker compose up -d identity-db
dotnet run --project services/identity/Identity.Api
```

### Run the Event API without Docker
```bash
docker compose up -d event-db
dotnet run --project services/event/Event.Api
```

## Repo layout
```
services/identity/      Identity API + tests + Dockerfile
services/event/         Event API + tests + Dockerfile
services/booking/       Booking API + tests + Dockerfile
docs/                   SRS, stand-up log
git push -u origin HEAD
jira/backlog.csv        Epics, stories with acceptance criteria, tasks
.github/workflows/      CI (CD comes in Sprint 3)
docker-compose.yml      Databases, Kafka, Kafka UI, services
```

## Branching
`main` is deployed, `develop` is integration, and work happens in `feature/CP-<n>-short-name`. Commit messages and PR titles start with the Jira key, for example `CP-12 add create event endpoint`.

## Docs
- [Requirements (SRS)](docs/SRS.md)
- [Stand-up log](docs/standup-log.md)
