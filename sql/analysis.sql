set search_path = public, tiger;

-- Schema to hold derived spatial analytics artifacts
create schema if not exists analysis;

-- Metadata describing each logical layer that can be processed
create table if not exists analysis.layer_metadata (
    layer text primary key,
    display_name text not null,
    source_table regclass not null,
    source_id_column text not null default 'id',
    source_name_column text not null default 'nome',
    source_status_column text not null default 'status',
    source_geom_column text not null default 'geom',
    default_buffer_m numeric,
    color_hex text,
    icon_id text,
    category text,
    is_active boolean not null default true,
    created_at timestamptz not null default now(),
    updated_at timestamptz not null default now(),
    last_buffer_refresh timestamptz,
    last_voronoi_refresh timestamptz
);

create or replace function analysis.touch_layer_metadata()
returns trigger
language plpgsql
as $$
begin
    new.updated_at := now();
    return new;
end;
$$;

drop trigger if exists trg_layer_metadata_touch on analysis.layer_metadata;
create trigger trg_layer_metadata_touch
before update on analysis.layer_metadata
for each row
execute function analysis.touch_layer_metadata();

-- Derived buffers for each feature
create table if not exists analysis.buffers (
    layer text not null,
    feature_id text not null,
    distance_m numeric not null,
    geom geometry(Polygon, 4326) not null,
    metadata jsonb,
    created_at timestamptz not null default now(),
    primary key (layer, feature_id, distance_m)
);

create index if not exists idx_buffers_layer_geom
    on analysis.buffers
    using gist (geom);

-- Voronoi polygons per layer
create table if not exists analysis.voronoi (
    layer text not null,
    feature_id text not null,
    geom geometry(Polygon, 4326) not null,
    metadata jsonb,
    created_at timestamptz not null default now(),
    primary key (layer, feature_id)
);

create index if not exists idx_voronoi_layer_geom
    on analysis.voronoi
    using gist (geom);

-- Refresh buffer geometries for a layer
create or replace function analysis.refresh_buffers(p_layer text, p_distance numeric default null)
returns integer
language plpgsql
as $$
declare
    v_meta analysis.layer_metadata%rowtype;
    v_distance numeric;
    v_sql text;
    v_rows integer;
begin
    select *
      into v_meta
      from analysis.layer_metadata
     where layer = p_layer
       and is_active;

    if not found then
        raise exception 'Layer % not found or inactive in analysis.layer_metadata', p_layer;
    end if;

    v_distance := coalesce(p_distance, v_meta.default_buffer_m);
    if v_distance is null then
        raise exception 'No distance provided and default_buffer_m is null for layer %', p_layer;
    end if;

    execute format(
        'delete from analysis.buffers where layer = %L and distance_m = %s',
        p_layer,
        v_distance
    );

    v_sql := format(
        'insert into analysis.buffers (layer, feature_id, distance_m, geom, metadata)
         select
             %1$L as layer,
             (src.%2$I)::text as feature_id,
             %3$s as distance_m,
             ST_MakeValid(ST_SetSRID(ST_Buffer((src.%4$I)::geography, %3$s)::geometry, 4326)) as geom,
             jsonb_build_object(
                 ''layer'', %1$L,
                 ''nome'', src.%5$I,
                 ''status'', src.%6$I,
                 ''source_table'', %7$L,
                 ''buffer_m'', %3$s
             ) as metadata
         from %8$s as src;',
        p_layer,
        v_meta.source_id_column,
        v_distance,
        v_meta.source_geom_column,
        v_meta.source_name_column,
        v_meta.source_status_column,
        v_meta.source_table::text,
        v_meta.source_table::text
    );

    execute v_sql;
    GET DIAGNOSTICS v_rows = ROW_COUNT;

    update analysis.layer_metadata
       set last_buffer_refresh = now()
     where layer = p_layer;

    return coalesce(v_rows, 0);
end;
$$;

-- Rebuild Voronoi tessellation per layer
create or replace function analysis.refresh_voronoi(p_layer text)
returns integer
language plpgsql
as $$
declare
    v_meta analysis.layer_metadata%rowtype;
    v_sql text;
    v_rows integer;
begin
    select *
      into v_meta
      from analysis.layer_metadata
     where layer = p_layer
       and is_active;

    if not found then
        raise exception 'Layer % not found or inactive in analysis.layer_metadata', p_layer;
    end if;

    execute format('delete from analysis.voronoi where layer = %L', p_layer);

    v_sql := format(
        'with src as (
             select
                 (src.%1$I)::text as feature_id,
                 src.%2$I as name_value,
                 src.%3$I as status_value,
                 src.%4$I as geom
             from %5$s as src
         ),
         extent as (
             select ST_Buffer(ST_SetSRID(ST_Extent(geom)::geometry, 4326), 0.05) as geom
             from src
         ),
         voronoi_raw as (
             select (ST_Dump(ST_VoronoiPolygons(ST_Collect(geom)))).geom as geom
             from src
         ),
         matched as (
             select distinct on (s.feature_id)
                 s.feature_id,
                 s.name_value,
                 s.status_value,
                 ST_Intersection(v.geom, e.geom) as geom
             from voronoi_raw v
             cross join extent e
             join src s
               on ST_Covers(v.geom, s.geom)
             order by s.feature_id, ST_Area(v.geom) desc
         )
         insert into analysis.voronoi (layer, feature_id, geom, metadata)
         select
             %6$L as layer,
             feature_id,
             ST_MakeValid(geom) as geom,
             jsonb_build_object(
                 ''layer'', %6$L,
                 ''nome'', name_value,
                 ''status'', status_value,
                 ''source_table'', %7$L
             )
         from matched;',
        v_meta.source_id_column,
        v_meta.source_name_column,
        v_meta.source_status_column,
        v_meta.source_geom_column,
        v_meta.source_table::text,
        p_layer,
        v_meta.source_table::text
    );

    execute v_sql;
    GET DIAGNOSTICS v_rows = ROW_COUNT;

    update analysis.layer_metadata
       set last_voronoi_refresh = now()
     where layer = p_layer;

    return coalesce(v_rows, 0);
end;
$$;

-- Seed metadata for the core layers
insert into analysis.layer_metadata (layer, display_name, source_table, default_buffer_m, color_hex, icon_id, category)
values
    ('hospitais', 'Hospitais', 'public.hospitais', 1000, '#ef476f', 'hospital', 'saude'),
    ('ubs', 'Unidades Básicas de Saúde', 'public.ubs', 600, '#ff7f11', 'ubs', 'saude'),
    ('pronto_socorros', 'Prontos-Socorros', 'public.pronto_socorros', 800, '#ff4d6d', 'pronto-socorro', 'saude'),
    ('ambulatorios_de_especialidades', 'Ambulatórios de Especialidades', 'public.ambulatorios_de_especialidades', 700, '#ffb703', 'ambulatorio', 'saude'),
    ('bibliotecas', 'Bibliotecas', 'public.bibliotecas', 400, '#06d6a0', 'biblioteca', 'cultura'),
    ('bosques_e_pontos_de_leitura', 'Bosques e Pontos de Leitura', 'public.bosques_e_pontos_de_leitura', 300, '#118ab2', 'bosque', 'cultura'),
    ('museus', 'Museus', 'public.museus', 500, '#073b4c', 'museu', 'cultura')
on conflict (layer) do update
    set display_name = excluded.display_name,
        source_table = excluded.source_table,
        default_buffer_m = excluded.default_buffer_m,
        color_hex = excluded.color_hex,
        icon_id = excluded.icon_id,
        category = excluded.category,
        is_active = true;

