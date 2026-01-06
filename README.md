# Learning Platform - mikroservisna aplikacija
> **Predmet**: Napredne tehnike programiranja  
> **Student**: Mihajlo Ćuić  
> **Ciljna Ocena**: 10

## Opis
Learning Platform je informacioni sistem koji ima za cilj da omogući:
- pretragu i praćenje kurseva stranih jezika
- efikasno polaganje ispita
- praćenje napretka studenata kroz lekcije i testove
- upravljanje materijalima i generisanje izveštaja

U pitanju je **WPF desktop aplikacija** sa mikroservisnom backend arhitekturom.

## Uloge Korisnika
### Studenti
- Pretraga dostupnih kurseva i ispita
- Prijava/Odjava sa dostupnih kurseva i ispita
- Odustajanje od već upisanog kursa
- Pregled aktivnih i završenih kurseva i ispita
- praćenje lekcija na kursu (pristup materijalima, rešavanje mini testova)
- polaganje ispita i pregled njihovih rezultata
- Pregled i uređivanje ličnog profila
- Pregled notifikacija

### Profesori
- Upravljanje kursevima (CRUD operacije vezane za njih)
- Upravljanje ispitima (CRUD operacije vezane za njih)
- Upravljanje lekcijama i materijalima kursa
- Pretraga sopstvenih kurseva i ispita
- Prihvatanje/Odbijanje zahteva studenata za upis na kurs

### Direktor
- Upravljanje kursevima (CRUD operacije vezane za njih), **dodela profesora prilikom kreiranja kursa**
- Upravljanje ispitima (CRUD operacije vezane za njih), **dodela profesora prilikom kreiranja ispita**
- Upravljanje profesorima (CRUD operacije vezane za njih)
- Pretraga svih kurseva, ispita i profesora koji su deo sistema
- Validacija i odobravanje rezultata ispita pre slanja studentima
- Generisanje izveštaja i statistike (popularnost jezika, stopa završavanja/odustajanja od kursa po nivou, odnos završenih kurseva i položenih ispita)

## Funkcionalnosti
- Pretraga i filtriranje kurseva i ispita
- Prijava/Odjava sa dostupnih kurseva i ispita
- Praćenje kurseva i polaganje ispita
- Upravljanje kursevima, lekcijama i ispitima
- Pregled profila
- Notifikacije
- Izveštaji

## Dodatne funkcionalnosti
- Implementacija API gateway-a
- Implementacija analitike u formi grafikona koji će biti predstavljeni u izveštajima
- Kombinacija relacionih i NoSQL baza podataka

## Arhitektura
### Mikroservisi
1. AUTH_SERVICE: Autentifikacija (registracija, login, logout) i Autorizacija (provera permisija)
2. USER_SERVICE: CRUD vezan za profile korisnika, lični podaci
3. COURSE_SERVICE: CRUD vezan za kurseve, lekcije i materijali, prijava/odjava, tj. prihvatanje/odbijanje zahteva, upisa na kurs, odustajanje od kursa
4. EXAM_SERVICE: CRUD vezan za ispite, formiranje testova (pitanja, odgovori i ključ), prijava/odjava za ispit, ocenjivanje testova
5. NOTIFICATION_SERVICE: Slanje notifikacija od strane sistema (rezultati ispita, završavanje kursa, dodeljen kurs ili ispit...)

### Baze podataka
- SQL (POSTGRESQL) za korisnike, kurseve, lekcije i ispite.
- NoSQL (MongoDB) za notifikacije i potencijalno pretrage

### API Gateway
- Centralna tačka pristupa za sve mikroservise
- Autentifikacija i routing zahteva

### Komunikacija između servisa
- **Sinhrona**: REST API (HTTP/JSON)
- **Potencijalno Asinhrona**: (za diplomski): Message broker (RabbitMQ)

### DevOps - potencijalno (za diplomski)
- Docker za kontejnerizaciju
