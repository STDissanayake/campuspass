# CampusPass: Software Requirements Specification

Version 0.1 · 13 Dec 2026

## 1. Purpose
CampusPass lets campus organizers publish events and lets students book tickets. Organizers get live seat counts and reports. Students get notifications when something changes.

**Problem:** campus events are managed through spreadsheets and chat groups, so organizers overbook, students miss cancellations, and nobody has attendance data.

## 2. Users
| Role | Can do |
|---|---|
| Student | Register, browse events, book and cancel tickets, see own bookings and notifications |
| Organizer | Everything a student can, plus create and manage own events and view reports for them |
| Admin | Manage user roles, view all events and reports |

## 3. Scope
**In scope:** accounts and roles, event management, booking with capacity control, notifications, filtered reports with CSV export.
**Out of scope (v1):** payments, seat maps, QR check-in, email or SMS delivery (notifications are stored and shown in the app).

## 4. Architecture overview
Four independently deployable services behind one gateway. Each owns its database and communicates through REST (synchronous) or Kafka (asynchronous).

| Service | Responsibility | Database |
|---|---|---|
| Identity | Users, login (JWT), roles | identity |
| Event | Events and capacity | events |
| Booking | Bookings, capacity check | bookings |
| Notification and Reports | Consumes events, stores notifications, builds reports | notifications |

Frontend: React. Gateway: YARP. Messaging: Apache Kafka. Monitoring: Prometheus and Grafana. Hosting: Azure VM with Docker Compose.

### Kafka topics
| Topic | Produced by | Consumed by |
|---|---|---|
| user.registered | Identity | Notification and Reports |
| event.created | Event | Notification and Reports |
| event.cancelled | Event | Booking, Notification and Reports |
| booking.created | Booking | Event, Notification and Reports |
| booking.cancelled | Booking | Event, Notification and Reports |

## 5. Functional requirements
Full acceptance criteria are in `jira/backlog.csv`.

| ID | Requirement | Service |
|---|---|---|
| FR-01 | A visitor can register with email and password; new accounts are Students | Identity |
| FR-02 | A user can log in and receives a JWT with id, email and role | Identity |
| FR-03 | An Admin can change a user's role | Identity |
| FR-04 | A user can update their own name | Identity |
| FR-05 | An Organizer can create an event (title, venue, start time, capacity) | Event |
| FR-06 | An Organizer can edit or cancel their own event | Event |
| FR-07 | A Student can browse and search upcoming events with paging | Event |
| FR-08 | Remaining seats are shown and kept up to date | Event |
| FR-09 | A Student can book one ticket per event | Booking |
| FR-10 | A Student can cancel their booking before the event starts | Booking |
| FR-11 | A Student can list their bookings | Booking |
| FR-12 | Booking is refused when the event is full, with no overbooking under concurrent requests | Booking |
| FR-13 | A booking confirmation notification is created from a Kafka event | Notification |
| FR-14 | Booked students are notified when an event is cancelled | Notification |
| FR-15 | An Organizer can generate bookings reports with filters and grouping | Reports |
| FR-16 | A report can be exported as CSV | Reports |

## 6. Non-functional requirements
| ID | Requirement |
|---|---|
| NFR-01 | Performance: list events p95 under 500 ms with 100 concurrent users; report of 10,000 rows under 2 s |
| NFR-02 | Reliability: Kafka consumers are idempotent; failed messages go to a dead-letter topic after 3 retries |
| NFR-03 | Security: passwords hashed with BCrypt; JWT validated by every service; secrets only in environment variables or GitHub Secrets |
| NFR-04 | Observability: every service exposes /health and /metrics; logs carry a correlation ID |
| NFR-05 | Maintainability: unit-test coverage of 70% or more on business logic; CI must pass before merge |
| NFR-06 | Deployability: merge to main deploys automatically to Azure and runs a smoke test |

## 7. Technology
React, ASP.NET Core 8 Web API, EF Core, PostgreSQL 16, Apache Kafka (KRaft), YARP, Docker, GitHub Actions, Azure, Prometheus, Grafana, xUnit, Playwright, JMeter, Jira.

## 8. Deliverables per service (4 services)
| Service | User stories | CRUD | Tests |
|---|---|---|---|
| Identity | ID-1 to ID-4 | Users | Unit, API, load (login) |
| Event | EV-1 to EV-4 | Events | Unit, API, load (list) |
| Booking | BK-1 to BK-4 | Bookings | Unit, concurrency, load (spike) |
| Notification and Reports | NR-1 to NR-4 | Notifications, saved filters | Unit, idempotency, report performance |

## 9. Sprint plan
| Sprint | Dates | Focus |
|---|---|---|
| 1 | 7 to 13 Dec | SRS, backlog, repo, Compose, Identity |
| 2 | 14 to 20 Dec | Event, Booking, gateway, React |
| 3 | 21 to 27 Dec | Kafka, reports, CI/CD, Azure, monitoring |
| 4 | 28 Dec to 3 Jan | Tests (unit, Playwright, JMeter), docs, polish. 4 to 7 Jan buffer |

## 10. Risks
| Risk | Mitigation |
|---|---|
| Week 3 is overloaded | Kafka first; Azure deployment can fall back to local Compose |
| Overbooking under concurrency | Database-level check (unique constraint plus capacity query in a transaction), tested with parallel requests |
| Duplicate Kafka messages | Processed-event table in each consumer |
| Azure credits or network issues | Keep the full stack runnable locally with one command |
