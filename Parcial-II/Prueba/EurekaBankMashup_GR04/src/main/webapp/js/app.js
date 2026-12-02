document.addEventListener("DOMContentLoaded", function () {
    // Cargar saldo de una cuenta MU directamente en el conversor monetario
    document.querySelectorAll("[data-fill-importe]").forEach(function (btn) {
        btn.addEventListener("click", function () {
            var importeInput = document.getElementById("importe");
            var origenSelect = document.getElementById("origen");
            if (importeInput) {
                importeInput.value = btn.getAttribute("data-fill-importe");
                importeInput.focus();
            }
            if (origenSelect) {
                var moneda = btn.getAttribute("data-fill-origen");
                if (moneda) {
                    origenSelect.value = moneda;
                }
            }
        });
    });

    // Intercambiar moneda de origen y destino en la Oficina de Divisas MU
    var swapBtn = document.getElementById("btnSwapMonedas");
    if (swapBtn) {
        swapBtn.addEventListener("click", function () {
            var origen = document.getElementById("origen");
            var destino = document.getElementById("destino");
            if (origen && destino) {
                var temp = origen.value;
                origen.value = destino.value;
                destino.value = temp;
            }
        });
    }

    // Mostrar/ocultar cuenta destino según tipo de operación (DEPOSITO / RETIRO / TRANSFERENCIA)
    function sincronizarTipoOperacion(selectEl) {
        if (!selectEl) return;
        var form = selectEl.closest("form");
        if (!form) return;
        var grupoDestino = form.querySelector("[data-destino-group]");
        var inputDestino = form.querySelector("input[name='numeroCuentaDestino']");
        var submitBtn = form.querySelector("button[type='submit']");
        var esTransferencia = selectEl.value === "TRANSFERENCIA";

        if (grupoDestino) {
            grupoDestino.classList.toggle("hidden-field", !esTransferencia);
        }
        if (inputDestino) {
            inputDestino.required = esTransferencia;
            if (!esTransferencia) {
                inputDestino.value = "";
            }
        }
        if (submitBtn && submitBtn.hasAttribute("data-dynamic-label")) {
            if (selectEl.value === "DEPOSITO") {
                submitBtn.textContent = "Confirmar depósito";
            } else if (selectEl.value === "RETIRO") {
                submitBtn.textContent = "Confirmar retiro";
            } else {
                submitBtn.textContent = "Confirmar transferencia";
            }
        }
    }

    document.querySelectorAll("select[data-op-select]").forEach(function (sel) {
        sincronizarTipoOperacion(sel);
        sel.addEventListener("change", function () {
            sincronizarTipoOperacion(sel);
        });
    });

    // Modal unificado de operaciones bancarias (Depósito / Retiro / Transferencia)
    var modal = document.getElementById("modalOperacion");
    if (modal) {
        var selectCuenta = modal.querySelector("select[name='idCuenta']");
        var selectTipo = modal.querySelector("select[name='tipo']");
        var inputValor = modal.querySelector("input[name='valor']");

        function abrirModal(cuentaId, tipoOp) {
            if (selectCuenta && cuentaId) {
                selectCuenta.value = cuentaId;
            }
            if (selectTipo && tipoOp) {
                selectTipo.value = tipoOp;
            }
            sincronizarTipoOperacion(selectTipo);
            modal.classList.add("open");
            modal.setAttribute("aria-hidden", "false");
            if (inputValor) {
                setTimeout(function () { inputValor.focus(); }, 40);
            }
        }

        function cerrarModal() {
            modal.classList.remove("open");
            modal.setAttribute("aria-hidden", "true");
        }

        document.querySelectorAll("[data-open-op-modal]").forEach(function (btn) {
            btn.addEventListener("click", function () {
                abrirModal(
                    btn.getAttribute("data-cuenta-id"),
                    btn.getAttribute("data-op-tipo")
                );
            });
        });

        modal.querySelectorAll("[data-close-modal]").forEach(function (btn) {
            btn.addEventListener("click", cerrarModal);
        });

        modal.addEventListener("click", function (e) {
            if (e.target === modal) {
                cerrarModal();
            }
        });

        document.addEventListener("keydown", function (e) {
            if (e.key === "Escape" && modal.classList.contains("open")) {
                cerrarModal();
            }
        });
    }

    // Validación básica del lado cliente en formularios de movimientos
    document.querySelectorAll("form[data-validate-monto]").forEach(function (form) {
        form.addEventListener("submit", function (event) {
            var valorInput = form.querySelector("input[name='valor']");
            if (valorInput) {
                var monto = parseFloat(valorInput.value);
                if (isNaN(monto) || monto <= 0) {
                    event.preventDefault();
                    alert("El valor de la operación debe ser mayor que cero.");
                    valorInput.focus();
                    return;
                }
            }
            var submitBtn = form.querySelector("button[type='submit']");
            if (submitBtn) {
                submitBtn.disabled = true;
            }
        });
    });
});
