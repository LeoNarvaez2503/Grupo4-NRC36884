package ec.edu.monster.service;

import ec.edu.monster.model.Movimiento;
import ec.edu.monster.repository.CuentaRepository;
import ec.edu.monster.repository.MovimientoRepository;
import java.util.List;

public class MovimientoService {

    private final MovimientoRepository movimientoRepository;
    private final CuentaRepository cuentaRepository;

    public MovimientoService() {
        this(new MovimientoRepository(), new CuentaRepository());
    }

    public MovimientoService(MovimientoRepository movimientoRepository, CuentaRepository cuentaRepository) {
        this.movimientoRepository = movimientoRepository;
        this.cuentaRepository = cuentaRepository;
    }

    public List<Movimiento> listarPorCuenta(Long idCuenta) {
        return movimientoRepository.listarPorCuenta(idCuenta);
    }

    public List<Movimiento> listarPorCuentaAutorizada(Long idCuenta, Long idCliente) {
        if (!cuentaRepository.perteneceAlCliente(idCuenta, idCliente)) {
            throw new SecurityException("Acceso denegado: la cuenta no pertenece al cliente autenticado");
        }
        return movimientoRepository.listarPorCuenta(idCuenta);
    }

    public List<Movimiento> listarUltimosPorCliente(Long idCliente, int limite) {
        return movimientoRepository.listarUltimosPorCliente(idCliente, limite);
    }
}
