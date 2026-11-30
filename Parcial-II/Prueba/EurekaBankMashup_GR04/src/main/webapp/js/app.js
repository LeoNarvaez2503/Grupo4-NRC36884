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
