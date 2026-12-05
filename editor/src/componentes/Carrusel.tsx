import { IconChevronLeft, IconChevronRight, IconPlayerPlay, IconPlus, IconRepeat, IconX } from "@tabler/icons-react";
import { Switch } from "radix-ui";
import { cambiar, useEstado } from "../estado/tienda";
import { useT } from "../i18n";
import { enviar } from "../puente/puente";

const DURACIONES = [5, 10, 15, 30, 60, 120, 300] as const;

function textoDuracion(seg: number): string {
  return seg >= 60 && seg % 60 === 0 ? `${seg / 60}m` : `${seg}s`;
}

export function Carrusel() {
  const t = useT();
  const carrusel = useEstado((e) => e.ajustes.carrusel);
  const temas = useEstado((e) => e.temas);
  const edicionId = useEstado((e) => e.edicionId);

  const porId = new Map(temas.map((tm) => [tm.id, tm]));
  const ranuras = carrusel.temas.map((id, i) => ({ id, indice: i, tema: porId.get(id) }));

  function actualizar(cambios: { activo?: boolean; segundos?: number; temas?: string[] }) {
    const nuevo = {
      activo: cambios.activo ?? carrusel.activo,
      segundos: cambios.segundos ?? carrusel.segundos,
      temas: cambios.temas ?? carrusel.temas,
    };
    cambiar((e) => ({
      ajustes: {
        ...e.ajustes,
        carrusel: { ...e.ajustes.carrusel, ...nuevo, pausado: false },
      },
    }));
    enviar({ tipo: "carrusel.cambiar", ...nuevo });
  }

  function quitar(indice: number) {
    const siguientes = carrusel.temas.filter((_, i) => i !== indice);
    actualizar({ temas: siguientes, activo: siguientes.length === 0 ? false : carrusel.activo });
  }

  function mover(indice: number, delta: -1 | 1) {
    const destino = indice + delta;
    if (destino < 0 || destino >= carrusel.temas.length) return;
    const copia = [...carrusel.temas];
    [copia[indice], copia[destino]] = [copia[destino]!, copia[indice]!];
    actualizar({ temas: copia });
  }

  function agregarActual() {
    if (!edicionId) return;
    actualizar({ temas: [...carrusel.temas, edicionId] });
  }

  const duraciones = DURACIONES.includes(carrusel.segundos as (typeof DURACIONES)[number])
    ? [...DURACIONES]
    : [...DURACIONES, carrusel.segundos].sort((a, b) => a - b);

  return (
    <section
      aria-label={t("carrusel.titulo")}
      className="shrink-0 border-t border-borde bg-panel/80 px-4 py-3"
    >
      <div className="mb-2.5 flex flex-wrap items-center gap-3">
        <div className="flex items-center gap-2">
          <IconRepeat size={16} aria-hidden className={carrusel.activo ? "text-acento" : "text-texto-3"} />
          <h2 className="text-[13px] font-semibold text-texto">{t("carrusel.titulo")}</h2>
          <Switch.Root
            checked={carrusel.activo}
            disabled={carrusel.temas.length === 0}
            aria-label={t("carrusel.activar")}
            onCheckedChange={(activo) => actualizar({ activo })}
            className="h-5 w-9 shrink-0 rounded-full bg-campo p-0.5 transition-colors disabled:opacity-40 data-[state=checked]:bg-acento"
          >
            <Switch.Thumb className="block size-4 rounded-full bg-texto transition-transform data-[state=checked]:translate-x-4 data-[state=checked]:bg-sobre-acento" />
          </Switch.Root>
          {carrusel.activo && !carrusel.pausado && carrusel.temas.length >= 2 && (
            <span className="flex items-center gap-1.5 rounded-full bg-realce px-2 py-0.5 text-[11px] text-exito">
              <span aria-hidden className="size-1.5 rounded-full bg-exito" />
              {t("carrusel.rotando")}
            </span>
          )}
          {carrusel.activo && carrusel.pausado && (
            <button
              type="button"
              onClick={() => enviar({ tipo: "carrusel.reanudar" })}
              className="flex items-center gap-1 rounded-full bg-realce px-2 py-0.5 text-[11px] text-aviso hover:bg-campo"
            >
              <IconPlayerPlay size={11} aria-hidden />
              {t("carrusel.pausado")} · {t("carrusel.reanudar")}
            </button>
          )}
        </div>

        <div className="ml-auto flex items-center gap-2">
          <label className="flex items-center gap-1.5 text-[12px] text-texto-2">
            <span>{t("carrusel.duracion")}:</span>
            <select
              value={carrusel.segundos}
              onChange={(e) => actualizar({ segundos: Number(e.target.value) })}
              className="cifras h-7 rounded-control border border-borde bg-campo px-2 text-[12px] text-texto outline-none focus-visible:border-acento"
            >
              {duraciones.map((s) => (
                <option key={s} value={s} className="bg-panel text-texto">
                  {textoDuracion(s)}
                </option>
              ))}
            </select>
          </label>
          {edicionId && (
            <button
              type="button"
              onClick={agregarActual}
              className="flex h-7 items-center gap-1 rounded-control border border-borde px-2 text-[12px] text-texto-2 hover:border-borde-fuerte hover:bg-realce hover:text-texto"
            >
              <IconPlus size={13} aria-hidden />
              {t("carrusel.agregarActual")}
            </button>
          )}
          <button
            type="button"
            onClick={() => cambiar({ dialogo: "galeria-carrusel" })}
            className="flex h-7 items-center gap-1 rounded-control bg-acento/15 px-2.5 text-[12px] font-medium text-acento hover:bg-acento/25"
          >
            <IconPlus size={14} aria-hidden />
            {t("carrusel.agregar")}
          </button>
        </div>
      </div>

      {ranuras.length === 0 ? (
        <button
          type="button"
          onClick={() => cambiar({ dialogo: "galeria-carrusel" })}
          className="flex h-[74px] w-full items-center justify-center gap-2 rounded-[8px] border border-dashed border-borde text-[12px] text-texto-3 hover:border-borde-fuerte hover:bg-realce/40 hover:text-texto-2"
        >
          <IconPlus size={16} aria-hidden />
          {t("carrusel.vacio")}
        </button>
      ) : (
        <div className="flex items-center gap-2.5 overflow-x-auto pb-1 pt-1">
          {ranuras.map((r) => {
            const esActual = carrusel.activo && carrusel.indice === r.indice;
            return (
              <div key={`${r.id}-${r.indice}`} className="group relative shrink-0">
                <button
                  type="button"
                  onClick={() => r.tema && enviar({ tipo: "tema.abrir", id: r.id })}
                  title={r.tema?.nombre ?? r.id}
                  className={`flex w-[92px] flex-col overflow-hidden rounded-[7px] border bg-fondo text-left transition-colors ${
                    esActual
                      ? "border-acento ring-1 ring-acento"
                      : "border-borde hover:border-borde-fuerte"
                  }`}
                >
                  <div className="relative aspect-[4/3] w-full overflow-hidden bg-realce">
                    {r.tema?.miniatura ? (
                      <img src={r.tema.miniatura} alt="" loading="lazy" className="size-full object-cover" draggable={false} />
                    ) : (
                      <span className="flex size-full items-center justify-center p-1 text-center text-[10px] text-texto-3">
                        {r.tema?.nombre ?? r.id}
                      </span>
                    )}
                    {esActual && <span aria-hidden className="absolute bottom-1 right-1 size-2 rounded-full bg-exito ring-2 ring-fondo" />}
                  </div>
                  <span className="truncate px-1.5 py-1 text-[11px] text-texto-2">{r.tema?.nombre ?? r.id}</span>
                </button>
                <button
                  type="button"
                  onClick={() => quitar(r.indice)}
                  aria-label={t("carrusel.quitar")}
                  title={t("carrusel.quitar")}
                  className="absolute -right-1.5 -top-1.5 flex size-5 items-center justify-center rounded-full border border-borde bg-panel text-texto-2 opacity-0 shadow transition-opacity hover:border-peligro hover:text-peligro group-hover:opacity-100 focus-visible:opacity-100"
                >
                  <IconX size={11} aria-hidden />
                </button>
                {ranuras.length > 1 && (
                  <div className="absolute left-1 top-1 flex gap-0.5 opacity-0 transition-opacity group-hover:opacity-100">
                    {r.indice > 0 && (
                      <button
                        type="button"
                        onClick={() => mover(r.indice, -1)}
                        aria-label={t("carrusel.moverIzq")}
                        className="flex size-4 items-center justify-center rounded bg-fondo/85 text-texto-2 hover:text-texto"
                      >
                        <IconChevronLeft size={11} aria-hidden />
                      </button>
                    )}
                    {r.indice < ranuras.length - 1 && (
                      <button
                        type="button"
                        onClick={() => mover(r.indice, 1)}
                        aria-label={t("carrusel.moverDer")}
                        className="flex size-4 items-center justify-center rounded bg-fondo/85 text-texto-2 hover:text-texto"
                      >
                        <IconChevronRight size={11} aria-hidden />
                      </button>
                    )}
                  </div>
                )}
              </div>
            );
          })}
          <button
            type="button"
            onClick={() => cambiar({ dialogo: "galeria-carrusel" })}
            aria-label={t("carrusel.agregar")}
            title={t("carrusel.agregar")}
            className="flex h-[88px] w-[72px] shrink-0 flex-col items-center justify-center gap-1 rounded-[7px] border border-dashed border-borde-fuerte text-texto-3 hover:bg-realce/40 hover:text-texto"
          >
            <IconPlus size={18} aria-hidden />
          </button>
        </div>
      )}
    </section>
  );
}
