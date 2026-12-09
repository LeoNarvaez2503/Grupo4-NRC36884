package ec.edu.monster.cliesc.mashup;

import com.github.sarxos.webcam.Webcam;
import com.google.zxing.BinaryBitmap;
import com.google.zxing.MultiFormatReader;
import com.google.zxing.Result;
import com.google.zxing.client.j2se.BufferedImageLuminanceSource;
import com.google.zxing.common.HybridBinarizer;
import ec.edu.monster.cliesc.controller.AppControlador;
import ec.edu.monster.cliesc.model.ResultadoOperacion;
import java.awt.BorderLayout;
import java.awt.Color;
import java.awt.Dimension;
import java.awt.FlowLayout;
import java.awt.Font;
import java.awt.GridLayout;
import java.awt.Window;
import java.awt.event.WindowAdapter;
import java.awt.event.WindowEvent;
import java.awt.image.BufferedImage;
import java.io.File;
import java.time.LocalDateTime;
import java.time.format.DateTimeFormatter;
import java.util.concurrent.atomic.AtomicBoolean;
import javax.imageio.ImageIO;
import javax.swing.BorderFactory;
import javax.swing.ImageIcon;
import javax.swing.JButton;
import javax.swing.JComboBox;
import javax.swing.JDialog;
import javax.swing.JFileChooser;
import javax.swing.JLabel;
import javax.swing.JOptionPane;
import javax.swing.JPanel;
import javax.swing.JScrollPane;
import javax.swing.JTable;
import javax.swing.JTextArea;
import javax.swing.JTextField;
import javax.swing.SwingConstants;
import javax.swing.SwingUtilities;
import javax.swing.SwingWorker;
import javax.swing.filechooser.FileNameExtensionFilter;
import javax.swing.table.DefaultTableModel;

/**
 * Panel Swing moderno para Pagos mediante Códigos QR (ZXing + Transferencia ACID real).
 */
public class PagoQRPanel extends JPanel {

    private static final Color BG_PAGE = new Color(248, 250, 252);
    private static final Color BORDER_CARD = new Color(226, 232, 240);
    private static final Color PRIMARY = new Color(37, 99, 235);
    private static final Color SUCCESS = new Color(5, 150, 105);
    private static final Color SLATE = new Color(51, 65, 85);

    private final AppControlador controlador;
    private final Runnable onPagoExitoso;

    private final JComboBox<MashupService.ComercioQR> cmbComercios = new JComboBox<>();
    private final JLabel lblQrImagen = new JLabel("", SwingConstants.CENTER);
    private final JTextField txtPayload = new JTextField();
    private final JTextField txtCuentaOrigen = new JTextField("001-0001");
    private final JTextField txtMonto = new JTextField("25.00");
    private final JButton btnPagar = new JButton("Confirmar y Pagar con QR");
    private final JTextArea txtComprobante = new JTextArea(7, 30);
    private final DefaultTableModel modeloHistorial = new DefaultTableModel(
            new Object[]{"Operación", "Comercio", "Origen", "Destino", "Monto USD", "Fecha"}, 0);

    private BufferedImage qrActual;

    public PagoQRPanel(AppControlador controlador, Runnable onPagoExitoso) {
        this.controlador = controlador;
        this.onPagoExitoso = onPagoExitoso;

        setLayout(new GridLayout(1, 2, 16, 16));
        setBorder(BorderFactory.createEmptyBorder(18, 18, 18, 18));
        setBackground(BG_PAGE);

        for (MashupService.ComercioQR c : MashupService.catalogoComercios()) {
            cmbComercios.addItem(c);
        }

        // Panel izquierdo: QR + formulario de pago
        JPanel izq = new JPanel(new BorderLayout(12, 12));
        izq.setBackground(Color.WHITE);
        izq.setBorder(BorderFactory.createCompoundBorder(
                BorderFactory.createLineBorder(BORDER_CARD, 1, true),
                BorderFactory.createEmptyBorder(16, 16, 16, 16)));

        JPanel topCom = new JPanel(new GridLayout(2, 1, 6, 6));
        topCom.setBackground(Color.WHITE);
        JLabel lblTit = new JLabel("Pagos con Códigos QR (ZXing + ACID)");
        lblTit.setFont(new Font("SansSerif", Font.BOLD, 16));
        lblTit.setForeground(new Color(15, 23, 42));
        topCom.add(lblTit);
        topCom.add(cmbComercios);
        izq.add(topCom, BorderLayout.NORTH);

        lblQrImagen.setOpaque(true);
        lblQrImagen.setBackground(BG_PAGE);
        lblQrImagen.setBorder(BorderFactory.createLineBorder(BORDER_CARD, 1, true));
        izq.add(lblQrImagen, BorderLayout.CENTER);

        JPanel accionesQR = new JPanel(new GridLayout(1, 3, 6, 6));
        accionesQR.setBackground(Color.WHITE);
        JButton btnGuardarQR = crearBoton("Guardar QR", SLATE);
        JButton btnCargarQR = crearBoton("Imagen QR", SLATE);
        JButton btnCamaraQR = crearBoton("Escanear Cámara", PRIMARY);
        accionesQR.add(btnGuardarQR);
        accionesQR.add(btnCargarQR);
        accionesQR.add(btnCamaraQR);

        JPanel formPago = new JPanel(new BorderLayout(8, 8));
        formPago.setBackground(Color.WHITE);
        formPago.add(accionesQR, BorderLayout.NORTH);

        JPanel camposPago = new JPanel(new GridLayout(4, 2, 8, 8));
        camposPago.setBackground(Color.WHITE);
        camposPago.add(crearLabel("Payload QR:"));
        camposPago.add(txtPayload);
        camposPago.add(crearLabel("Cuenta Origen:"));
        camposPago.add(txtCuentaOrigen);
        camposPago.add(crearLabel("Monto (USD):"));
        camposPago.add(txtMonto);
        camposPago.add(new JLabel(""));
        ButtonFx.aplicar(btnPagar, SUCCESS, Color.WHITE);
        camposPago.add(btnPagar);
        formPago.add(camposPago, BorderLayout.CENTER);

        izq.add(formPago, BorderLayout.SOUTH);

        // Panel derecho: Comprobante + Historial
        JPanel der = new JPanel(new BorderLayout(12, 12));
        der.setBackground(Color.WHITE);
        der.setBorder(BorderFactory.createCompoundBorder(
                BorderFactory.createLineBorder(BORDER_CARD, 1, true),
                BorderFactory.createEmptyBorder(16, 16, 16, 16)));

        txtComprobante.setEditable(false);
        txtComprobante.setBackground(new Color(240, 253, 244));
        txtComprobante.setForeground(new Color(22, 101, 52));
        txtComprobante.setFont(new Font("SansSerif", Font.PLAIN, 13));
        txtComprobante.setText("Aún no se han realizado pagos QR en esta sesión.");
        txtComprobante.setBorder(BorderFactory.createCompoundBorder(
                BorderFactory.createTitledBorder("Comprobante Electrónico"),
                BorderFactory.createEmptyBorder(6, 8, 6, 8)));
        der.add(txtComprobante, BorderLayout.NORTH);

        JTable tabla = new JTable(modeloHistorial);
        tabla.setRowHeight(28);
        tabla.setShowGrid(false);
        JScrollPane scroll = new JScrollPane(tabla);
        scroll.setBorder(BorderFactory.createTitledBorder("Historial de Pagos QR"));
        der.add(scroll, BorderLayout.CENTER);

        add(izq);
        add(der);

        cmbComercios.addActionListener(e -> actualizarComercioSeleccionado());
        btnGuardarQR.addActionListener(e -> guardarQR());
        btnCargarQR.addActionListener(e -> cargarYDecodificarQR());
        btnCamaraQR.addActionListener(e -> escanearConCamara());
        btnPagar.addActionListener(e -> ejecutarPago());

        actualizarComercioSeleccionado();
    }

    private JButton crearBoton(String texto, Color bg) {
        JButton b = new JButton(texto);
        ButtonFx.aplicar(b, bg, Color.WHITE);
        b.setFont(new Font("SansSerif", Font.BOLD, 12));
        return b;
    }

    private JLabel crearLabel(String texto) {
        JLabel l = new JLabel(texto);
        l.setFont(new Font("SansSerif", Font.BOLD, 12));
        l.setForeground(SLATE);
        return l;
    }

    private void actualizarComercioSeleccionado() {
        MashupService.ComercioQR com = (MashupService.ComercioQR) cmbComercios.getSelectedItem();
        if (com != null) {
            txtPayload.setText(com.getPayload());
            txtPayload.setCaretPosition(0);
            regenerarImagenQR(com.getPayload());
        }
    }

    private void regenerarImagenQR(String payload) {
        try {
            qrActual = MashupService.generarQR(payload, 210);
            lblQrImagen.setIcon(new ImageIcon(qrActual));
            lblQrImagen.setText("");
        } catch (Exception ex) {
            lblQrImagen.setIcon(null);
            lblQrImagen.setText("Error QR: " + ex.getMessage());
        }
    }

    private void guardarQR() {
        if (qrActual == null) return;
        JFileChooser fc = new JFileChooser();
        fc.setSelectedFile(new File("eureka_qr.png"));
        if (fc.showSaveDialog(this) == JFileChooser.APPROVE_OPTION) {
            try {
                ImageIO.write(qrActual, "PNG", fc.getSelectedFile());
                JOptionPane.showMessageDialog(this, "Código QR guardado correctamente.");
            } catch (Exception ex) {
                JOptionPane.showMessageDialog(this, "No se pudo guardar: " + ex.getMessage(), "Error", JOptionPane.ERROR_MESSAGE);
            }
        }
    }

    private void cargarYDecodificarQR() {
        JFileChooser fc = new JFileChooser();
        fc.setFileFilter(new FileNameExtensionFilter("Imágenes PNG/JPG", "png", "jpg", "jpeg"));
        if (fc.showOpenDialog(this) == JFileChooser.APPROVE_OPTION) {
            try {
                String texto = MashupService.decodificarQR(fc.getSelectedFile());
                txtPayload.setText(texto);
                regenerarImagenQR(texto);
                MashupService.ComercioQR c = MashupService.parsearPayloadQR(texto);
                if (c != null) {
                    JOptionPane.showMessageDialog(this, "QR decodificado: " + c.nombre + " (Cuenta " + c.numeroCuenta + ")");
                } else {
                    JOptionPane.showMessageDialog(this, "QR leído pero no corresponde a EurekaBank: " + texto, "Aviso", JOptionPane.WARNING_MESSAGE);
                }
            } catch (Exception ex) {
                JOptionPane.showMessageDialog(this, "No se pudo leer el QR: " + ex.getMessage(), "Error", JOptionPane.ERROR_MESSAGE);
            }
        }
    }

    private void escanearConCamara() {
        Window owner = SwingUtilities.getWindowAncestor(this);
        JDialog dialog = new JDialog(owner, "Escáner QR con Cámara - EurekaBank", JDialog.ModalityType.APPLICATION_MODAL);
        dialog.setSize(520, 440);
        dialog.setLocationRelativeTo(this);
        dialog.setLayout(new BorderLayout(10, 10));

        JLabel lblVideo = new JLabel("Iniciando cámara...", SwingConstants.CENTER);
        lblVideo.setPreferredSize(new Dimension(480, 340));
        lblVideo.setOpaque(true);
        lblVideo.setBackground(new Color(15, 23, 42));
        lblVideo.setForeground(Color.WHITE);

        JButton btnCancelar = crearBoton("Cancelar", SLATE);
        JPanel footer = new JPanel(new FlowLayout(FlowLayout.RIGHT));
        footer.add(btnCancelar);

        dialog.add(lblVideo, BorderLayout.CENTER);
        dialog.add(footer, BorderLayout.SOUTH);

        AtomicBoolean activo = new AtomicBoolean(true);
        final Webcam[] webcamRef = new Webcam[1];

        Runnable cerrarTodo = () -> {
            activo.set(false);
            if (webcamRef[0] != null && webcamRef[0].isOpen()) {
                try {
                    webcamRef[0].close();
                } catch (Exception ignored) {
                }
            }
            dialog.dispose();
        };

        btnCancelar.addActionListener(e -> cerrarTodo.run());
        dialog.addWindowListener(new WindowAdapter() {
            @Override
            public void windowClosing(WindowEvent e) {
                activo.set(false);
                if (webcamRef[0] != null && webcamRef[0].isOpen()) {
                    try {
                        webcamRef[0].close();
                    } catch (Exception ignored) {
                    }
                }
            }
        });

        Thread camThread = new Thread(() -> {
            try {
                Webcam webcam = Webcam.getDefault();
                if (webcam == null) {
                    SwingUtilities.invokeLater(() -> {
                        cerrarTodo.run();
                        JOptionPane.showMessageDialog(PagoQRPanel.this,
                                "No se detectó ninguna cámara conectada.\nPuede usar 'Imagen QR' o seleccionar un comercio del catálogo.",
                                "Cámara no disponible", JOptionPane.INFORMATION_MESSAGE);
                    });
                    return;
                }
                webcamRef[0] = webcam;
                webcam.setViewSize(new Dimension(640, 480));
                webcam.open();

                MultiFormatReader reader = new MultiFormatReader();
                while (activo.get() && webcam.isOpen()) {
                    BufferedImage frame = webcam.getImage();
                    if (frame != null) {
                        BufferedImage preview = frame;
                        SwingUtilities.invokeLater(() -> {
                            if (activo.get()) {
                                lblVideo.setText("");
                                lblVideo.setIcon(new ImageIcon(preview.getScaledInstance(480, 340, java.awt.Image.SCALE_FAST)));
                            }
                        });
                        try {
                            BinaryBitmap bitmap = new BinaryBitmap(new HybridBinarizer(new BufferedImageLuminanceSource(frame)));
                            Result res = reader.decode(bitmap);
                            if (res != null && res.getText() != null && !res.getText().isBlank()) {
                                String texto = res.getText();
                                SwingUtilities.invokeLater(() -> {
                                    cerrarTodo.run();
                                    txtPayload.setText(texto);
                                    regenerarImagenQR(texto);
                                    MashupService.ComercioQR c = MashupService.parsearPayloadQR(texto);
                                    if (c != null) {
                                        JOptionPane.showMessageDialog(PagoQRPanel.this,
                                                "QR escaneado: " + c.nombre + " (Cuenta " + c.numeroCuenta + ")");
                                    } else {
                                        JOptionPane.showMessageDialog(PagoQRPanel.this,
                                                "QR leído pero no corresponde a EurekaBank: " + texto,
                                                "Aviso", JOptionPane.WARNING_MESSAGE);
                                    }
                                });
                                return;
                            }
                        } catch (Exception ignored) {
                            // Frame sin código QR detectado todavía
                        }
                    }
                    Thread.sleep(80);
                }
            } catch (Exception ex) {
                SwingUtilities.invokeLater(() -> {
                    cerrarTodo.run();
                    JOptionPane.showMessageDialog(PagoQRPanel.this,
                            "No se pudo iniciar la cámara: " + ex.getMessage() + "\nPuede usar 'Imagen QR'.",
                            "Error de Cámara", JOptionPane.WARNING_MESSAGE);
                });
            }
        }, "qr-webcam-scanner");
        camThread.setDaemon(true);
        camThread.start();

        dialog.setVisible(true);
    }

    private void ejecutarPago() {
        MashupService.ComercioQR comercio = MashupService.parsearPayloadQR(txtPayload.getText());
        if (comercio == null) {
            JOptionPane.showMessageDialog(this, "Payload QR inválido. Use EUREKA-QR|cuenta|nombre|ruc.", "Validación", JOptionPane.WARNING_MESSAGE);
            return;
        }
        String origen = txtCuentaOrigen.getText().trim();
        if (origen.isEmpty() || origen.equals(comercio.numeroCuenta)) {
            JOptionPane.showMessageDialog(this, "Ingrese una cuenta origen distinta a la del comercio (" + comercio.numeroCuenta + ").", "Validación", JOptionPane.WARNING_MESSAGE);
            return;
        }
        double monto;
        try {
            monto = Double.parseDouble(txtMonto.getText().trim().replace(",", "."));
            if (monto <= 0) throw new NumberFormatException();
        } catch (Exception ex) {
            JOptionPane.showMessageDialog(this, "Ingrese un monto válido mayor a cero.", "Validación", JOptionPane.WARNING_MESSAGE);
            return;
        }

        int conf = JOptionPane.showConfirmDialog(this,
                String.format("¿Confirmar pago QR de $ %.2f USD a %s (Cuenta %s) desde %s?",
                        monto, comercio.nombre, comercio.numeroCuenta, origen),
                "Confirmar Pago QR", JOptionPane.YES_NO_OPTION);
        if (conf != JOptionPane.YES_OPTION) return;

        btnPagar.setEnabled(false);
        new SwingWorker<ResultadoOperacion, Void>() {
            @Override
            protected ResultadoOperacion doInBackground() {
                return controlador.transferir(origen, comercio.numeroCuenta, monto);
            }

            @Override
            protected void done() {
                btnPagar.setEnabled(true);
                try {
                    ResultadoOperacion res = get();
                    if (res.isExito()) {
                        String fecha = LocalDateTime.now().format(DateTimeFormatter.ofPattern("yyyy-MM-dd HH:mm:ss"));
                        String op = res.getNumeroOperacion() != null ? res.getNumeroOperacion() : "QR-OK";
                        txtComprobante.setText(
                                "Operación  : " + op + "\n" +
                                "Comercio   : " + comercio.nombre + " (RUC " + comercio.ruc + ")\n" +
                                "Origen     : " + origen + "  ->  Destino: " + comercio.numeroCuenta + "\n" +
                                String.format("Monto      : $ %.2f USD  |  Saldo post: $ %.2f USD\n", monto, res.getSaldoActual()) +
                                "Fecha      : " + fecha
                        );
                        modeloHistorial.insertRow(0, new Object[]{op, comercio.nombre, origen, comercio.numeroCuenta, String.format("%.2f", monto), fecha});
                        if (onPagoExitoso != null) onPagoExitoso.run();
                    } else {
                        JOptionPane.showMessageDialog(PagoQRPanel.this, "Pago rechazado: " + res.getMensaje(), "Error", JOptionPane.ERROR_MESSAGE);
                    }
                } catch (Exception ex) {
                    JOptionPane.showMessageDialog(PagoQRPanel.this, "Error procesando pago: " + ex.getMessage(), "Error", JOptionPane.ERROR_MESSAGE);
                }
            }
        }.execute();
    }
}
