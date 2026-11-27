using PROmaderas.Abstracciones.Models;

namespace PROmaderas.Abstracciones.AccesoADatos
{
	public interface IProductoRepositorio


	{
		Task<List<ProductoAD>> ObtenerTodos();
		// CDP-INV-18: incluye los tipos de tarima inactivos (para consultar su historial).
		Task<List<ProductoAD>> ObtenerTodosIncluyendoInactivos();
		Task<ProductoAD?> ObtenerPorId(int id);
		Task<CategoriaAD?> ObtenerCategoriaPorId(int id);
		Task<List<CategoriaAD>> ObtenerCategorias();
		Task<ProductoAD> Crear(ProductoAD producto);
		Task<ProductoAD> Actualizar(ProductoAD producto);
		Task<bool> ExisteDuplicado(string codigo, string nombre);
		Task<bool> Eliminar(int id);
		Task<bool> Existe(int id);
		Task<List<ProductoAD>> BuscarPorNombre(string nombre);
		Task<List<ProductoAD>> FiltrarPorCategoria(int? categoriaId);
        Task<(List<ProductoAD> productos, int totalRegistros)> ObtenerPaginado(
    int pagina,
    int registrosPorPagina,
    string? filtroNombre,
    int? categoriaId,
    bool? filtroEstado);

        Task<List<InventarioExistenciaDTO>> ObtenerExistenciasActuales(int? idTipoTarima, bool incluirInactivos = false);
        Task<List<InventarioMovimientoDTO>> ObtenerHistorialMovimientos(int? idTipoTarima);
        Task RegistrarAjusteInventario(AjusteInventarioDTO ajuste);
        Task<ProductoAD> CambiarEstadoTipoTarima(int id);
    }
}