import { IconCheck, IconLayoutGrid, IconPlus, IconRepeat, IconSearch, IconX } from "@tabler/icons-react";
import { ContextMenu, Dialog } from "radix-ui";
import { useMemo, useState } from "react";
import { cambiar, useEstado } from "../estado/tienda";
import { useT, type Clave } from "../i18n";
import { enviar } from "../puente/puente";
import type { TemaResumen } from "../puente/tipos";

type Categoria = "todas" | "propios" | "relojes" | "comunidad" | "gallery" | "tech" | "hud" | "light" | "nature" | "static";

const ORDEN_CATEGORIAS: { id: Categoria; clave: Clave }[] = [
  { id: "todas", clave: "temas.cat.todas" },
  { id: "propios", clave: "temas.cat.propios" },
  { id: "relojes", clave: "temas.cat.relojes" },
  { id: "comunidad", clave: "temas.cat.comunidad" },
  { id: "gallery", clave: "temas.cat.gallery" },
  { id: "tech", clave: "temas.cat.tech" },
  { id: "hud", clave: "temas.cat.hud" },
  { id: "light", clave: "temas.cat.light" },
  { id: "nature", clave: "temas.cat.nature" },
  { id: "static", clave: "temas.cat.static" },
];

const itemMenu = "flex cursor-default items-center rounded-control px-2.5 py-1.5 outline-none data-highlighted:bg-campo";

export function categoriaDe(t: TemaResumen): Exclude<Categoria, "todas"> {
  const id = t.id.toLowerCase();
  const nombre = t.nombre.toLowerCase();
  if (id.startsWith("clockface-") || nombre.startsWith("clockface ")) return "relojes";
  if (id.startsWith("comm-") || nombre.startsWith("community ")) return "comunidad";
  if (id.startsWith("trcc-static-") || nombre.startsWith("static ")) return "static";
  if (id.startsWith("trcc-a") || nombre.startsWith("gallery ")) return "gallery";
  if (id.startsWith("trcc-b") || nombre.startsWith("tech ")) return "tech";
  if (id.startsWith("trcc-c") || nombre.startsWith("hud ")) return "hud";
  if (id.startsWith("trcc-d") || nombre.startsWith("light ")) return "light";
  if (id.startsWith("trcc-e") || nombre.startsWith("nature ")) return "nature";
  return "propios";
}

export function GaleriaTemas() {
  const t = useT();
  const dialogo = useEstado((e) => e.dialogo);
  const abierto = dialogo === "galeria" || dialogo === "galeria-carrusel";
  const modoCarrusel = dialogo === "galeria-carrusel";
  const temas = useEstado((e) => e.temas);
  const edicion = useEstado((e) => e.edicionId);
  const activo = useEstado((e) => e.activo);
  const carrusel = useEstado((e) => e.ajustes.carrusel);
  const [categoria, setCategoria] = useState<Categoria>("todas");
  const [busqueda, setBusqueda] = useState("");

  const conteos = useMemo(() => {
    const mapa: Record<Categoria, number> = {
      todas: temas.length,
      propios: 0,
      relojes: 0,
      comunidad: 0,
      gallery: 0,
      tech: 0,
      hud: 0,
      light: 0,
      nature: 0,
      static: 0,
    };
    for (const tm of temas) {
      mapa[categoriaDe(tm)] += 1;
    }
    return mapa;
  }, [temas]);

  const enCarrusel = useMemo(() => {
    const mapa = new Map<string, number>();
    for (const id of carrusel.temas) {
      mapa.set(id, (mapa.get(id) ?? 0) + 1);
    }
    return mapa;
  }, [carrusel.temas]);

  const filtrados = useMemo(() => {
    const q = busqueda.trim().toLowerCase();
    return temas.filter((tm) => {
      if (categoria !== "todas" && categoriaDe(tm) !== categoria) return false;
      if (q && !tm.nombre.toLowerCase().includes(q) && !tm.id.toLowerCase().includes(q)) return false;
      return true;
    });
  }, [temas, categoria, busqueda]);

  function cerrar() {
    cambiar({ dialogo: null });
  }

  function agregarAlCarrusel(id: string) {
    const temasNuevos = [...carrusel.temas, id];
    cambiar((e) => ({
      ajustes: {
        ...e.ajustes,
        carrusel: { ...e.ajustes.carrusel, temas: temasNuevos },
      },
    }));
    enviar({ tipo: "carrusel.cambiar", temas: temasNuevos });
  }

  function abrirTema(id: string) {
    if (modoCarrusel) {
      agregarAlCarrusel(id);
      return;
    }
    if (id !== edicion) enviar({ tipo: "tema.abrir", id });
    cerrar();
  }

  return (
    <Dialog.Root open={abierto} onOpenChange={(v) => { if (!v) cerrar(); }}>
      <Dialog.Portal>
        <Dialog.Overlay className="fixed inset-0 z-40 bg-black/65" />
        <Dialog.Content
          aria-describedby={undefined}
          className="fixed left-1/2 top-1/2 z-50 flex h-[min(760px,88vh)] w-[min(1080px,94vw)] -translate-x-1/2 -translate-y-1/2 flex-col overflow-hidden rounded-panel border border-borde bg-panel shadow-2xl"
        >
          <div className="flex h-12 shrink-0 items-center gap-3 border-b border-borde px-4">
            {modoCarrusel ? (
              <IconRepeat size={18} aria-hidden className="text-acento" />
            ) : (
              <IconLayoutGrid size={18} aria-hidden className="text-acento" />
            )}
            <Dialog.Title className="text-[14px] font-semibold">
              {modoCarrusel ? t("carrusel.agregar") : t("temas.galeriaTitulo")}
            </Dialog.Title>
            <span className="cifras rounded-full bg-realce px-2 py-0.5 text-[12px] text-texto-2">{filtrados.length}</span>
            <div className="relative ml-auto w-60">
              <IconSearch size={15} aria-hidden className="pointer-events-none absolute left-2.5 top-1/2 -translate-y-1/2 text-texto-3" />
              <input
                type="text"
                value={busqueda}
                onChange={(e) => setBusqueda(e.target.value)}
                placeholder={t("temas.buscar")}
                aria-label={t("temas.buscar")}
                className="h-8 w-full rounded-control border border-borde bg-campo pl-8 pr-7 text-[13px] text-texto placeholder:text-texto-3 outline-none focus-visible:border-acento"
              />
              {busqueda && (
                <button
                  type="button"
                  onClick={() => setBusqueda("")}
                  aria-label={t("barra.cerrarAviso")}
                  className="absolute right-1.5 top-1/2 flex size-5 -translate-y-1/2 items-center justify-center rounded text-texto-3 hover:text-texto"
                >
                  <IconX size={13} aria-hidden />
                </button>
              )}
            </div>
            {modoCarrusel ? (
              <button
                type="button"
                onClick={cerrar}
                className="h-8 rounded-control bg-acento px-3.5 text-[12px] font-semibold text-sobre-acento hover:brightness-110"
              >
                {t("carrusel.listo")}
              </button>
            ) : (
              <button
                type="button"
                onClick={() => cambiar({ dialogo: "nuevo" })}
                className="flex h-8 items-center gap-1.5 rounded-control border border-borde px-2.5 text-[12px] font-medium text-texto-2 hover:border-borde-fuerte hover:text-texto"
              >
                <IconPlus size={15} aria-hidden />
                {t("temas.nuevo")}
              </button>
            )}
            <Dialog.Close
              aria-label={t("ajustes.cerrar")}
              className="flex size-8 items-center justify-center rounded-control text-texto-2 hover:bg-realce hover:text-texto"
            >
              <IconX size={18} aria-hidden />
            </Dialog.Close>
          </div>

          {modoCarrusel && (
            <div className="flex shrink-0 items-center justify-between border-b border-borde bg-acento/10 px-4 py-2 text-[12px] text-acento">
              <span>{t("carrusel.elegirBanner", { total: carrusel.temas.length })}</span>
            </div>
          )}

          <div className="flex shrink-0 flex-wrap items-center gap-1.5 border-b border-borde bg-fondo/40 px-4 py-2.5" role="tablist">
            {ORDEN_CATEGORIAS.filter((c) => c.id === "todas" || conteos[c.id] > 0).map((c) => {
              const seleccionada = categoria === c.id;
              return (
                <button
                  key={c.id}
                  type="button"
                  role="tab"
                  aria-selected={seleccionada}
                  onClick={() => setCategoria(c.id)}
                  className={`flex h-7 items-center gap-1.5 rounded-control px-2.5 text-[12px] font-medium transition-colors ${
                    seleccionada
                      ? "bg-acento text-sobre-acento"
                      : "bg-realce text-texto-2 hover:bg-campo hover:text-texto"
                  }`}
                >
                  <span>{t(c.clave)}</span>
                  <span className={`cifras text-[11px] ${seleccionada ? "text-sobre-acento/80" : "text-texto-3"}`}>
                    {conteos[c.id]}
                  </span>
                </button>
              );
            })}
          </div>

          <div className="min-h-0 flex-1 overflow-y-auto p-4">
            {filtrados.length === 0 ? (
              <div className="flex h-full items-center justify-center text-texto-3">{t("temas.sinResultados")}</div>
            ) : (
              <ul className="grid grid-cols-[repeat(auto-fill,minmax(160px,1fr))] gap-3">
                {filtrados.map((tm) => {
                  const esEdicion = tm.id === edicion;
                  const esActivo = tm.id === activo;
                  const veces = enCarrusel.get(tm.id) ?? 0;
                  return (
                    <li key={tm.id}>
                      <ContextMenu.Root>
                        <ContextMenu.Trigger asChild>
                          <button
                            type="button"
                            onClick={() => abrirTema(tm.id)}
                            aria-current={!modoCarrusel && esEdicion}
                            title={`${tm.nombre}${esActivo ? ` · ${t("temas.enPantalla")}` : ""}. ${t("temas.masOpciones")}`}
                            className={`group flex w-full flex-col overflow-hidden rounded-[8px] border bg-fondo text-left transition-colors ${
                              (modoCarrusel ? veces > 0 : esEdicion)
                                ? "border-acento ring-1 ring-acento"
                                : "border-borde hover:border-borde-fuerte"
                            }`}
                          >
                            <div className="relative aspect-[4/3] w-full overflow-hidden bg-realce">
                              {tm.miniatura ? (
                                <img
                                  src={tm.miniatura}
                                  alt=""
                                  loading="lazy"
                                  decoding="async"
                                  className="size-full object-cover transition-transform duration-150 group-hover:scale-[1.03]"
                                  draggable={false}
                                />
                              ) : (
                                <span className="flex size-full items-center justify-center p-2 text-center text-[12px] text-texto-3">
                                  {tm.nombre}
                                </span>
                              )}
                              {veces > 0 && (
                                <span className="cifras absolute left-1.5 top-1.5 flex items-center gap-1 rounded-full bg-acento px-2 py-0.5 text-[11px] font-semibold text-sobre-acento">
                                  <IconRepeat size={11} aria-hidden />
                                  ×{veces}
                                </span>
                              )}
                              {!modoCarrusel && esActivo && (
                                <span className="absolute right-1.5 top-1.5 flex items-center gap-1 rounded-full bg-fondo/85 px-2 py-0.5 text-[11px] font-medium text-exito backdrop-blur-xs">
                                  <IconCheck size={12} aria-hidden />
                                  {t("temas.enPantalla")}
                                </span>
                              )}
                            </div>
                            <div className="flex items-center gap-1.5 px-2.5 py-2">
                              <span className="truncate text-[12px] font-medium text-texto">{tm.nombre}</span>
                            </div>
                          </button>
                        </ContextMenu.Trigger>
                        <ContextMenu.Portal>
                          <ContextMenu.Content className="z-50 min-w-44 rounded-panel border border-borde bg-realce p-1">
                            <ContextMenu.Item
                              className={itemMenu}
                              onSelect={() => {
                                if (tm.id !== edicion) enviar({ tipo: "tema.abrir", id: tm.id });
                                cerrar();
                              }}
                            >
                              {t("temas.abrir")}
                            </ContextMenu.Item>
                            <ContextMenu.Item className={itemMenu} onSelect={() => agregarAlCarrusel(tm.id)}>
                              {t("carrusel.agregarMenu")}
                            </ContextMenu.Item>
                            <ContextMenu.Item
                              className={itemMenu}
                              onSelect={() => {
                                enviar({ tipo: "tema.duplicar", id: tm.id });
                                cerrar();
                              }}
                            >
                              {t("temas.duplicar")}
                            </ContextMenu.Item>
                            <ContextMenu.Separator className="my-1 h-px bg-borde" />
                            <ContextMenu.Item
                              className={`${itemMenu} text-peligro`}
                              onSelect={() => {
                                if (window.confirm(t("temas.confirmarPapelera", { nombre: tm.nombre }))) {
                                  enviar({ tipo: "tema.borrar", id: tm.id });
                                }
                              }}
                            >
                              {t("temas.papelera")}
                            </ContextMenu.Item>
                          </ContextMenu.Content>
                        </ContextMenu.Portal>
                      </ContextMenu.Root>
                    </li>
                  );
                })}
              </ul>
            )}
          </div>
        </Dialog.Content>
      </Dialog.Portal>
    </Dialog.Root>
  );
}
