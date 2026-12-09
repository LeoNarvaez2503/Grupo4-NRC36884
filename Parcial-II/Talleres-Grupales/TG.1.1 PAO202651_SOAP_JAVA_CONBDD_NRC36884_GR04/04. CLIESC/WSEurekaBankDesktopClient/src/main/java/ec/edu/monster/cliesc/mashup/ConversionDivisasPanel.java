package ec.edu.monster.cliesc.mashup;

import java.awt.BorderLayout;
import java.awt.Color;
import java.awt.Dimension;
import java.awt.Font;
import java.awt.GridBagConstraints;
import java.awt.GridBagLayout;
import java.awt.Insets;
import java.math.BigDecimal;
import javax.swing.BorderFactory;
import javax.swing.JButton;
import javax.swing.JComboBox;
import javax.swing.JLabel;
import javax.swing.JOptionPane;
import javax.swing.JPanel;
import javax.swing.JTextArea;
import javax.swing.JTextField;
import javax.swing.SwingWorker;

/**
 * Panel Swing moderno para Conversión Monetaria en vivo (Frankfurter API v2).
 */
public class ConversionDivisasPanel extends JPanel {

    private static final String[] MONEDAS = {"USD", "EUR", "GBP", "JPY", "CAD", "CHF", "MXN", "BRL"};
    private static final Color BG_PAGE = new Color(248, 250, 252);
    private static final Color BORDER_CARD = new Color(226, 232, 240);
    private static final Color PRIMARY = new Color(37, 99, 235);
    private static final Color DARK_TEXT = new Color(15, 23, 42);

    private final JComboBox<String> cmbOrigen = new JComboBox<>(MONEDAS);
    private final JComboBox<String> cmbDestino = new JComboBox<>(MONEDAS);
    private final JTextField txtMonto = new JTextField("100.00", 16);
    private final JButton btnConvertir = new JButton("Convertir Divisa (Frankfurter API)");
    private final JTextArea txtResultado = new JTextArea(10, 40);

    public ConversionDivisasPanel() {
        setLayout(new BorderLayout(16, 16));
        setBorder(BorderFactory.createEmptyBorder(20, 20, 20, 20));
        setBackground(BG_PAGE);

        cmbOrigen.setSelectedItem("USD");
        cmbDestino.setSelectedItem("EUR");

        JPanel form = new JPanel(new GridBagLayout());
        form.setBackground(Color.WHITE);
        form.setBorder(BorderFactory.createCompoundBorder(
                BorderFactory.createLineBorder(BORDER_CARD, 1, true),
                BorderFactory.createEmptyBorder(20, 22, 20, 22)));

        GridBagConstraints gbc = new GridBagConstraints();
        gbc.insets = new Insets(8, 8, 8, 8);
        gbc.fill = GridBagConstraints.HORIZONTAL;

        JLabel titulo = new JLabel("Conversión Monetaria en Vivo (Frankfurter API v2)");
        titulo.setFont(new Font("SansSerif", Font.BOLD, 17));
        titulo.setForeground(DARK_TEXT);
        gbc.gridx = 0; gbc.gridy = 0; gbc.gridwidth = 2;
        form.add(titulo, gbc);

        gbc.gridwidth = 1;
        gbc.gridx = 0; gbc.gridy = 1; form.add(crearLabel("Moneda Origen:"), gbc);
        gbc.gridx = 1; form.add(cmbOrigen, gbc);

        gbc.gridx = 0; gbc.gridy = 2; form.add(crearLabel("Moneda Destino:"), gbc);
        gbc.gridx = 1; form.add(cmbDestino, gbc);

        gbc.gridx = 0; gbc.gridy = 3; form.add(crearLabel("Monto:"), gbc);
        gbc.gridx = 1; form.add(txtMonto, gbc);

        ButtonFx.aplicar(btnConvertir, PRIMARY, Color.WHITE);
        btnConvertir.setPreferredSize(new Dimension(260, 38));
        gbc.gridx = 0; gbc.gridy = 4; gbc.gridwidth = 2;
        form.add(btnConvertir, gbc);

        JPanel cardResultado = new JPanel(new BorderLayout(8, 8));
        cardResultado.setBackground(Color.WHITE);
        cardResultado.setBorder(BorderFactory.createCompoundBorder(
                BorderFactory.createLineBorder(BORDER_CARD, 1, true),
                BorderFactory.createEmptyBorder(18, 20, 18, 20)));

        JLabel lblRes = new JLabel("Resultado de Conversión");
        lblRes.setFont(new Font("SansSerif", Font.BOLD, 15));
        lblRes.setForeground(DARK_TEXT);
        cardResultado.add(lblRes, BorderLayout.NORTH);

        txtResultado.setEditable(false);
        txtResultado.setBackground(new Color(248, 250, 252));
        txtResultado.setForeground(DARK_TEXT);
        txtResultado.setFont(new Font("SansSerif", Font.PLAIN, 14));
        txtResultado.setBorder(BorderFactory.createCompoundBorder(
                BorderFactory.createLineBorder(BORDER_CARD, 1, true),
                BorderFactory.createEmptyBorder(14, 14, 14, 14)));
        txtResultado.setText("Seleccione monedas, ingrese un monto y presione 'Convertir Divisa'.");
        cardResultado.add(txtResultado, BorderLayout.CENTER);

        add(form, BorderLayout.NORTH);
        add(cardResultado, BorderLayout.CENTER);

        btnConvertir.addActionListener(e -> ejecutarConversion());
    }

    private JLabel crearLabel(String texto) {
        JLabel l = new JLabel(texto);
        l.setFont(new Font("SansSerif", Font.BOLD, 13));
        l.setForeground(new Color(51, 65, 85));
        return l;
    }

    private void ejecutarConversion() {
        BigDecimal monto;
        try {
            monto = new BigDecimal(txtMonto.getText().trim().replace(",", "."));
            if (monto.compareTo(BigDecimal.ZERO) <= 0) throw new NumberFormatException();
        } catch (Exception ex) {
            JOptionPane.showMessageDialog(this, "Ingrese un monto numérico mayor a cero.", "Validación", JOptionPane.WARNING_MESSAGE);
            return;
        }
        String orig = String.valueOf(cmbOrigen.getSelectedItem());
        String dest = String.valueOf(cmbDestino.getSelectedItem());
        btnConvertir.setEnabled(false);
        txtResultado.setText("Consultando Frankfurter API...");

        new SwingWorker<MashupService.TasaResultado, Void>() {
            @Override
            protected MashupService.TasaResultado doInBackground() throws Exception {
                return MashupService.convertirDivisa(orig, dest, monto);
            }

            @Override
            protected void done() {
                btnConvertir.setEnabled(true);
                try {
                    MashupService.TasaResultado r = get();
                    txtResultado.setText(
                            "Par de monedas   :  " + r.origen + "  ->  " + r.destino + "\n\n" +
                            "Monto original   :  " + r.montoOriginal + " " + r.origen + "\n" +
                            "Tasa de cambio   :  1 " + r.origen + " = " + r.tasa + " " + r.destino + "\n" +
                            "Total convertido :  " + r.montoConvertido + " " + r.destino + "\n\n" +
                            "Fecha referencia :  " + r.fecha + "\n" +
                            "Fuente           :  " + r.fuente + " (caché 5 min)"
                    );
                } catch (Exception ex) {
                    txtResultado.setText("Error al consultar tasa: " + ex.getMessage());
                }
            }
        }.execute();
    }
}
