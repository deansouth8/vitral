import { IconLayoutGrid, IconPlus } from "@tabler/icons-react";
import { ContextMenu } from "radix-ui";
import { useMemo } from "react";
import { cambiar, useEstado } from "../estado/tienda";
import { useT } from "../i18n";
import { enviar } from "../puente/puente";
import { categoriaDe } from "./GaleriaTemas";

const item = "flex cursor-default items-center rounded-control px-2.5 py-1.5 outline-none data-highlighted:bg-campo";
const MAX_TIRA = 8;

export function TusTemas() {
  const tr = useT();
  const temas = useEstado((e) => e.temas);
  const edicion = useEstado((e) => e.edicionId);
  const activo = useEstado((e) => e.activo);

  const visibles = useMemo(() => {
    if (temas.length <= MAX_TIRA) return temas;
    const propios = temas.filter((t) => categoriaDe(t) === "propios");
    const elegidos = [...propios];
    const agregarSiFalta = (id: string | null) => {
      if (!id || elegidos.some((t) => t.id === id)) return;
      const encontrado = temas.find((t) => t.id === id);
      if (encontrado) elegidos.unshift(encontrado);
    };
    agregarSiFalta(activo);
    agregarSiFalta(edicion);
    for (const tm of temas) {
      if (elegidos.length >= MAX_TIRA) break;
      if (!elegidos.some((x) => x.id === tm.id)) elegidos.push(tm);
    }
    return elegidos.slice(0, MAX_TIRA);
  }, [temas, edicion, activo]);

  const hayMas = temas.length > visibles.length;

  return (
    <section className="mt-auto shrink-0 border-t border-borde px-3 pb-3 pt-3" aria-label={tr("temas.titulo")}>
      <div className="flex items-center justify-between pb-2">
        <div className="flex items-center gap-1.5">
          <h2 className="text-[13px] font-semibold text-texto-2">{tr("temas.titulo")}</h2>
          <span className="cifras text-[11px] text-texto-3">{temas.length}</span>
        </div>
        <button
          type="button"
          onClick={() => cambiar({ dialogo: "galeria" })}
          className="flex h-6 items-center gap-1 rounded-control px-1.5 text-[12px] text-acento hover:bg-realce"
        >
          <IconLayoutGrid size={14} aria-hidden />
          {tr("temas.galeria")}
        </button>
      </div>
      <ul className="flex flex-wrap gap-2">
        {visibles.map((t) => (
          <li key={t.id}>
            <ContextMenu.Root>
              <ContextMenu.Trigger asChild>
                <button
                  type="button"
                  onClick={() => t.id !== edicion && enviar({ tipo: "tema.abrir", id: t.id })}
                  aria-current={t.id === edicion}
                  aria-label={`${t.nombre}${t.id === activo ? ` (${tr("temas.enPantalla")})` : ""}`}
                  title={`${t.nombre}${t.id === activo ? ` · ${tr("temas.enPantalla")}` : ""}. ${tr("temas.masOpciones")}`}
                  className="relative block h-[45px] w-[60px] overflow-hidden rounded-[4px] bg-fondo outline-offset-2 aria-[current=true]:outline-2 aria-[current=true]:outline-acento"
                >
                  {t.miniatura ? (
                    <img src={t.miniatura} alt="" loading="lazy" className="size-full object-cover" draggable={false} />
                  ) : (
                    <span className="flex size-full items-center justify-center p-1 text-center text-[11px] leading-tight text-texto-3">{t.nombre}</span>
                  )}
                  {t.id === activo && <span aria-hidden className="absolute bottom-1 right-1 size-2 rounded-full bg-exito ring-2 ring-fondo" />}
                </button>
              </ContextMenu.Trigger>
              <ContextMenu.Portal>
                <ContextMenu.Content className="z-50 min-w-40 rounded-panel border border-borde bg-realce p-1">
                  <ContextMenu.Item className={item} onSelect={() => enviar({ tipo: "tema.abrir", id: t.id })}>{tr("temas.abrir")}</ContextMenu.Item>
                  <ContextMenu.Item className={item} onSelect={() => enviar({ tipo: "tema.duplicar", id: t.id })}>{tr("temas.duplicar")}</ContextMenu.Item>
                  <ContextMenu.Separator className="my-1 h-px bg-borde" />
                  <ContextMenu.Item
                    className={`${item} text-peligro`}
                    onSelect={() => {
                      if (window.confirm(tr("temas.confirmarPapelera", { nombre: t.nombre }))) enviar({ tipo: "tema.borrar", id: t.id });
                    }}
                  >
                    {tr("temas.papelera")}
                  </ContextMenu.Item>
                </ContextMenu.Content>
              </ContextMenu.Portal>
            </ContextMenu.Root>
          </li>
        ))}
        <li>
          <button
            type="button"
            onClick={() => cambiar({ dialogo: "nuevo" })}
            aria-label={tr("temas.nuevo")}
            title={tr("temas.nuevo")}
            className="flex h-[45px] w-[60px] items-center justify-center rounded-[4px] border border-dashed border-borde-fuerte text-texto-3 hover:text-texto"
          >
            <IconPlus size={18} aria-hidden />
          </button>
        </li>
      </ul>
      {hayMas && (
        <button
          type="button"
          onClick={() => cambiar({ dialogo: "galeria" })}
          className="mt-2.5 flex h-8 w-full items-center justify-center gap-1.5 rounded-control border border-borde text-[12px] font-medium text-texto-2 hover:border-borde-fuerte hover:bg-realce hover:text-texto"
        >
          <IconLayoutGrid size={14} aria-hidden />
          {tr("temas.verTodos", { total: temas.length })}
        </button>
      )}
    </section>
  );
}
