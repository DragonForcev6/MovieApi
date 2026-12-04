-- Databasschema för MovieApi.
-- Används av GitHub Actions för att skapa en tom testdatabas,
-- men kan också köras lokalt för att återskapa databasen.

CREATE TABLE IF NOT EXISTS movies (
    id           INT          NOT NULL AUTO_INCREMENT PRIMARY KEY,
    title        VARCHAR(255) NOT NULL,
    director     VARCHAR(255) NOT NULL,
    release_year INT          NOT NULL
);

CREATE TABLE IF NOT EXISTS users (
    id            INT          NOT NULL AUTO_INCREMENT PRIMARY KEY,
    username      VARCHAR(50)  NOT NULL UNIQUE,
    password_hash VARCHAR(255) NOT NULL
);

-- Startdata
INSERT INTO movies (title, director, release_year) VALUES
    ('Interstellar', 'Christopher Nolan', 2014),
    ('The Matrix',   'The Wachowskis',    1999),
    ('Inception',    'Christopher Nolan', 2010);
