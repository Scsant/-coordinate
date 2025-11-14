set search_path = public, tiger;

create schema if not exists tiger;
create extension if not exists postgis with schema tiger;

drop domain if exists public.jsonb_not_null cascade;
create domain public.jsonb_not_null as jsonb not null;

-- Generic base columns comment
-- Each dataset table stores the cleaned attributes plus a raw JSONB payload
-- so we can progressively normalize more fields without losing information.

create table if not exists public.ambulatorios_de_especialidades (
    id integer primary key,
    nome text not null,
    descricao text,
    status text,
    tipo_operacao text,
    data_cadastro timestamptz,
    subcategoria_id integer,
    categoria_id integer,
    geom geometry(Point, 4326) not null,
    raw jsonb_not_null
);

create index if not exists ambulatorios_de_especialidades_geom_idx
    on public.ambulatorios_de_especialidades
    using gist (geom);

create table if not exists public.bibliotecas (
    id integer primary key,
    nome text not null,
    descricao text,
    status text,
    tipo_operacao text,
    data_cadastro timestamptz,
    subcategoria_id integer,
    categoria_id integer,
    geom geometry(Point, 4326) not null,
    raw jsonb_not_null
);

create index if not exists bibliotecas_geom_idx
    on public.bibliotecas
    using gist (geom);

create table if not exists public.bosques_e_pontos_de_leitura (
    id integer primary key,
    nome text not null,
    descricao text,
    status text,
    tipo_operacao text,
    data_cadastro timestamptz,
    subcategoria_id integer,
    categoria_id integer,
    geom geometry(Point, 4326) not null,
    raw jsonb_not_null
);

create index if not exists bosques_e_pontos_de_leitura_geom_idx
    on public.bosques_e_pontos_de_leitura
    using gist (geom);

create table if not exists public.hospitais (
    id integer primary key,
    nome text not null,
    descricao text,
    status text,
    tipo_operacao text,
    data_cadastro timestamptz,
    subcategoria_id integer,
    categoria_id integer,
    geom geometry(Point, 4326) not null,
    raw jsonb_not_null
);

create index if not exists hospitais_geom_idx
    on public.hospitais
    using gist (geom);

create table if not exists public.museus (
    id integer primary key,
    nome text not null,
    descricao text,
    status text,
    tipo_operacao text,
    data_cadastro timestamptz,
    subcategoria_id integer,
    categoria_id integer,
    geom geometry(Point, 4326) not null,
    raw jsonb_not_null
);

create index if not exists museus_geom_idx
    on public.museus
    using gist (geom);

create table if not exists public.pronto_socorros (
    id integer primary key,
    nome text not null,
    descricao text,
    status text,
    tipo_operacao text,
    data_cadastro timestamptz,
    subcategoria_id integer,
    categoria_id integer,
    geom geometry(Point, 4326) not null,
    raw jsonb_not_null
);

create index if not exists pronto_socorros_geom_idx
    on public.pronto_socorros
    using gist (geom);

create table if not exists public.ubs (
    id integer primary key,
    nome text not null,
    descricao text,
    status text,
    tipo_operacao text,
    data_cadastro timestamptz,
    subcategoria_id integer,
    categoria_id integer,
    geom geometry(Point, 4326) not null,
    raw jsonb_not_null
);

create index if not exists ubs_geom_idx
    on public.ubs
    using gist (geom);

