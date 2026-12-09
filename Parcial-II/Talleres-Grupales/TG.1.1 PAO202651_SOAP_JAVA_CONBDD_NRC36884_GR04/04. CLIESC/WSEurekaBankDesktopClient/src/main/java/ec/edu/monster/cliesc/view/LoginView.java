package ec.edu.monster.cliesc.view;

import ec.edu.monster.cliesc.controller.AppControlador;
import ec.edu.monster.cliesc.model.UsuarioSesion;
import javax.swing.JOptionPane;
import javax.swing.SwingWorker;

/**
 * Capa Vista (PatrÃ³n MVC Tradicional): Formulario NetBeans GUI de AutenticaciÃ³n de Ventanilla Swing.
 */
public class LoginView extends javax.swing.JFrame {

    private final AppControlador controlador;

    /**
     * Constructor por defecto para el diseÃ±ador NetBeans (Matisse).
     */
    public LoginView() {
        this(new AppControlador());
    }

    /**
     * Constructor con inyecciÃ³n del controlador MVC.
     * @param controlador Controlador de la aplicaciÃ³n
     */
    public LoginView(AppControlador controlador) {
        this.controlador = controlador;
        initComponents();
        cargarImagenSulley();
        aplicarDisenoModerno("SOAP");
        setLocationRelativeTo(null);
        getRootPane().setDefaultButton(btnIngresar);
    }

    private void aplicarDisenoModerno(String protocolo) {
        java.awt.Color navy = new java.awt.Color(15, 23, 42);
        java.awt.Color blue = new java.awt.Color(37, 99, 235);
        java.awt.Color sky = new java.awt.Color(56, 189, 248);
        java.awt.Color slateText = new java.awt.Color(51, 65, 85);

        javax.swing.JPanel root = new javax.swing.JPanel(new java.awt.BorderLayout());
        root.setBackground(java.awt.Color.WHITE);

        // Cabecera centrada estilo fintech
        javax.swing.JPanel header = new javax.swing.JPanel();
        header.setLayout(new javax.swing.BoxLayout(header, javax.swing.BoxLayout.Y_AXIS));
        header.setBackground(navy);
        header.setBorder(javax.swing.BorderFactory.createCompoundBorder(
                javax.swing.BorderFactory.createMatteBorder(0, 0, 3, 0, blue),
                javax.swing.BorderFactory.createEmptyBorder(22, 24, 20, 24)));

        lblLogo.setAlignmentX(java.awt.Component.CENTER_ALIGNMENT);
        lblTitulo.setAlignmentX(java.awt.Component.CENTER_ALIGNMENT);
        lblTitulo.setFont(new java.awt.Font("SansSerif", java.awt.Font.BOLD, 22));
        lblTitulo.setForeground(sky);
        lblSubtitulo.setAlignmentX(java.awt.Component.CENTER_ALIGNMENT);
        lblSubtitulo.setFont(new java.awt.Font("SansSerif", java.awt.Font.PLAIN, 12));
        lblSubtitulo.setForeground(new java.awt.Color(148, 163, 184));
        lblSubtitulo.setText("Acceso Seguro · Ventanilla " + protocolo + " (GR04)");

        header.add(lblLogo);
        header.add(javax.swing.Box.createVerticalStrut(10));
        header.add(lblTitulo);
        header.add(javax.swing.Box.createVerticalStrut(4));
        header.add(lblSubtitulo);

        // Formulario 100% simétrico
        javax.swing.JPanel form = new javax.swing.JPanel(new java.awt.GridBagLayout());
        form.setBackground(java.awt.Color.WHITE);
        form.setBorder(javax.swing.BorderFactory.createEmptyBorder(22, 36, 22, 36));

        java.awt.GridBagConstraints gbc = new java.awt.GridBagConstraints();
        gbc.gridx = 0;
        gbc.weightx = 1.0;
        gbc.fill = java.awt.GridBagConstraints.HORIZONTAL;
        gbc.anchor = java.awt.GridBagConstraints.WEST;

        for (javax.swing.JLabel l : new javax.swing.JLabel[]{jLabelUsuario, jLabelClave, jLabelVentanilla}) {
            l.setFont(new java.awt.Font("SansSerif", java.awt.Font.BOLD, 13));
            l.setForeground(slateText);
        }

        txtUsuario.setPreferredSize(new java.awt.Dimension(0, 38));
        txtClave.setPreferredSize(new java.awt.Dimension(0, 38));
        cmbVentanilla.setPreferredSize(new java.awt.Dimension(0, 38));

        btnIngresar.setText("INGRESAR AL SISTEMA");
        ec.edu.monster.cliesc.mashup.ButtonFx.aplicar(btnIngresar, blue, java.awt.Color.WHITE);
        btnIngresar.setFont(new java.awt.Font("SansSerif", java.awt.Font.BOLD, 14));
        btnIngresar.setPreferredSize(new java.awt.Dimension(0, 42));

        lblEstado.setHorizontalAlignment(javax.swing.SwingConstants.CENTER);
        lblEstado.setFont(new java.awt.Font("SansSerif", java.awt.Font.ITALIC, 12));
        lblEstado.setForeground(new java.awt.Color(100, 116, 139));

        int y = 0;
        gbc.gridy = y++; gbc.insets = new java.awt.Insets(0, 0, 5, 0); form.add(jLabelUsuario, gbc);
        gbc.gridy = y++; gbc.insets = new java.awt.Insets(0, 0, 14, 0); form.add(txtUsuario, gbc);
        gbc.gridy = y++; gbc.insets = new java.awt.Insets(0, 0, 5, 0); form.add(jLabelClave, gbc);
        gbc.gridy = y++; gbc.insets = new java.awt.Insets(0, 0, 14, 0); form.add(txtClave, gbc);
        gbc.gridy = y++; gbc.insets = new java.awt.Insets(0, 0, 5, 0); form.add(jLabelVentanilla, gbc);
        gbc.gridy = y++; gbc.insets = new java.awt.Insets(0, 0, 20, 0); form.add(cmbVentanilla, gbc);
        gbc.gridy = y++; gbc.insets = new java.awt.Insets(0, 0, 12, 0); form.add(btnIngresar, gbc);
        gbc.gridy = y;   gbc.insets = new java.awt.Insets(0, 0, 0, 0); form.add(lblEstado, gbc);

        root.add(header, java.awt.BorderLayout.NORTH);
        root.add(form, java.awt.BorderLayout.CENTER);
        setContentPane(root);
        setTitle("EurekaBank " + protocolo + " - Acceso Seguro");
        setSize(440, 560);
        setResizable(false);
    }

    private void cargarImagenSulley() {
        try {
            java.io.InputStream is = getClass().getResourceAsStream("/images/sullivan.png");
            if (is == null) {
                is = getClass().getResourceAsStream("/images/sullivan2.png");
            }
            if (is == null) {
                is = getClass().getClassLoader().getResourceAsStream("images/sullivan.png");
            }
            if (is != null) {
                java.awt.image.BufferedImage raw = javax.imageio.ImageIO.read(is);
                if (raw != null) {
                    java.awt.image.BufferedImage resized = new java.awt.image.BufferedImage(90, 90, java.awt.image.BufferedImage.TYPE_INT_ARGB);
                    java.awt.Graphics2D g2 = resized.createGraphics();
                    g2.setRenderingHint(java.awt.RenderingHints.KEY_INTERPOLATION, java.awt.RenderingHints.VALUE_INTERPOLATION_BILINEAR);
                    g2.setRenderingHint(java.awt.RenderingHints.KEY_RENDERING, java.awt.RenderingHints.VALUE_RENDER_QUALITY);
                    g2.setRenderingHint(java.awt.RenderingHints.KEY_ANTIALIASING, java.awt.RenderingHints.VALUE_ANTIALIAS_ON);
                    g2.drawImage(raw, 0, 0, 90, 90, null);
                    g2.dispose();
                    lblLogo.setIcon(new javax.swing.ImageIcon(resized));
                    lblLogo.setText("");
                    setIconImage(raw);
                }
            }
        } catch (Exception ignored) {
        }
    }

    /**
     * This method is called from within the constructor to initialize the form.
     * WARNING: Do NOT modify this code. The content of this method is always
     * regenerated by the Form Editor.
     */
    @SuppressWarnings("unchecked")
    // <editor-fold defaultstate="collapsed" desc="Generated Code">//GEN-BEGIN:initComponents
    private void initComponents() {

        lblLogo = new javax.swing.JLabel();
        lblTitulo = new javax.swing.JLabel();
        lblSubtitulo = new javax.swing.JLabel();
        jLabelUsuario = new javax.swing.JLabel();
        txtUsuario = new javax.swing.JTextField();
        jLabelClave = new javax.swing.JLabel();
        txtClave = new javax.swing.JPasswordField();
        jLabelVentanilla = new javax.swing.JLabel();
        cmbVentanilla = new javax.swing.JComboBox<>();
        btnIngresar = new javax.swing.JButton();
        lblEstado = new javax.swing.JLabel();

        setDefaultCloseOperation(javax.swing.WindowConstants.EXIT_ON_CLOSE);
        setTitle("EurekaBank - Acceso Seguro de Ventanilla");
        setResizable(false);

        lblLogo.setHorizontalAlignment(javax.swing.SwingConstants.CENTER);
        lblLogo.setIcon(new javax.swing.ImageIcon(getClass().getResource("/images/sullivan.png"))); // NOI18N
        lblLogo.setPreferredSize(new java.awt.Dimension(90, 90));

        lblTitulo.setFont(new java.awt.Font("Segoe UI", 1, 22)); // NOI18N
        lblTitulo.setForeground(new java.awt.Color(0, 51, 102));
        lblTitulo.setHorizontalAlignment(javax.swing.SwingConstants.CENTER);
        lblTitulo.setText("EUREKABANK");

        lblSubtitulo.setFont(new java.awt.Font("Segoe UI", 0, 13)); // NOI18N
        lblSubtitulo.setForeground(new java.awt.Color(102, 102, 102));
        lblSubtitulo.setHorizontalAlignment(javax.swing.SwingConstants.CENTER);
        lblSubtitulo.setText("Acceso Seguro a Ventanilla Transaccional");

        jLabelUsuario.setFont(new java.awt.Font("Segoe UI", 1, 13)); // NOI18N
        jLabelUsuario.setText("Usuario del Sistema:");

        txtUsuario.setFont(new java.awt.Font("Segoe UI", 0, 14)); // NOI18N
        txtUsuario.setText("Monster");

        jLabelClave.setFont(new java.awt.Font("Segoe UI", 1, 13)); // NOI18N
        jLabelClave.setText("Contrase\u00f1a:");

        txtClave.setFont(new java.awt.Font("Segoe UI", 0, 14)); // NOI18N
        txtClave.setText("Monster9");

        jLabelVentanilla.setFont(new java.awt.Font("Segoe UI", 1, 13)); // NOI18N
        jLabelVentanilla.setText("Ventanilla Asignada:");

        cmbVentanilla.setFont(new java.awt.Font("Segoe UI", 0, 14)); // NOI18N
        cmbVentanilla.setModel(new javax.swing.DefaultComboBoxModel<>(new String[] { "Ventanilla 1", "Ventanilla 2", "Ventanilla 3", "Ventanilla 4" }));

        btnIngresar.setBackground(new java.awt.Color(22, 74, 122));
        btnIngresar.setFont(new java.awt.Font("Segoe UI", 1, 14)); // NOI18N
        btnIngresar.setForeground(new java.awt.Color(22, 74, 122));
        btnIngresar.setText("INGRESAR AL SISTEMA");
        btnIngresar.setCursor(new java.awt.Cursor(java.awt.Cursor.DEFAULT_CURSOR));
        btnIngresar.addActionListener(new java.awt.event.ActionListener() {
            public void actionPerformed(java.awt.event.ActionEvent evt) {
                btnIngresarActionPerformed(evt);
            }
        });

        lblEstado.setFont(new java.awt.Font("Segoe UI", 2, 12)); // NOI18N
        lblEstado.setForeground(new java.awt.Color(102, 102, 102));
        lblEstado.setHorizontalAlignment(javax.swing.SwingConstants.CENTER);
        lblEstado.setText("Listo para conectar al servidor");

        javax.swing.GroupLayout layout = new javax.swing.GroupLayout(getContentPane());
        getContentPane().setLayout(layout);
        layout.setHorizontalGroup(
            layout.createParallelGroup(javax.swing.GroupLayout.Alignment.LEADING)
            .addGroup(layout.createSequentialGroup()
                .addGap(35, 35, 35)
                .addGroup(layout.createParallelGroup(javax.swing.GroupLayout.Alignment.LEADING, false)
                    .addComponent(lblLogo, javax.swing.GroupLayout.DEFAULT_SIZE, 380, Short.MAX_VALUE)
                    .addComponent(lblTitulo, javax.swing.GroupLayout.DEFAULT_SIZE, 380, Short.MAX_VALUE)
                    .addComponent(lblSubtitulo, javax.swing.GroupLayout.DEFAULT_SIZE, javax.swing.GroupLayout.DEFAULT_SIZE, Short.MAX_VALUE)
                    .addComponent(jLabelUsuario)
                    .addComponent(txtUsuario)
                    .addComponent(jLabelClave)
                    .addComponent(txtClave)
                    .addComponent(jLabelVentanilla)
                    .addComponent(cmbVentanilla, 0, javax.swing.GroupLayout.DEFAULT_SIZE, Short.MAX_VALUE)
                    .addComponent(btnIngresar, javax.swing.GroupLayout.DEFAULT_SIZE, javax.swing.GroupLayout.DEFAULT_SIZE, Short.MAX_VALUE)
                    .addComponent(lblEstado, javax.swing.GroupLayout.DEFAULT_SIZE, javax.swing.GroupLayout.DEFAULT_SIZE, Short.MAX_VALUE))
                .addContainerGap(35, Short.MAX_VALUE))
        );
        layout.setVerticalGroup(
            layout.createParallelGroup(javax.swing.GroupLayout.Alignment.LEADING)
            .addGroup(layout.createSequentialGroup()
                .addGap(20, 20, 20)
                .addComponent(lblLogo, javax.swing.GroupLayout.PREFERRED_SIZE, 90, javax.swing.GroupLayout.PREFERRED_SIZE)
                .addGap(10, 10, 10)
                .addComponent(lblTitulo)
                .addPreferredGap(javax.swing.LayoutStyle.ComponentPlacement.RELATED)
                .addComponent(lblSubtitulo)
                .addGap(20, 20, 20)
                .addComponent(jLabelUsuario)
                .addPreferredGap(javax.swing.LayoutStyle.ComponentPlacement.RELATED)
                .addComponent(txtUsuario, javax.swing.GroupLayout.PREFERRED_SIZE, 38, javax.swing.GroupLayout.PREFERRED_SIZE)
                .addGap(18, 18, 18)
                .addComponent(jLabelClave)
                .addPreferredGap(javax.swing.LayoutStyle.ComponentPlacement.RELATED)
                .addComponent(txtClave, javax.swing.GroupLayout.PREFERRED_SIZE, 38, javax.swing.GroupLayout.PREFERRED_SIZE)
                .addGap(18, 18, 18)
                .addComponent(jLabelVentanilla)
                .addPreferredGap(javax.swing.LayoutStyle.ComponentPlacement.RELATED)
                .addComponent(cmbVentanilla, javax.swing.GroupLayout.PREFERRED_SIZE, 38, javax.swing.GroupLayout.PREFERRED_SIZE)
                .addGap(22, 22, 22)
                .addComponent(btnIngresar, javax.swing.GroupLayout.PREFERRED_SIZE, 45, javax.swing.GroupLayout.PREFERRED_SIZE)
                .addPreferredGap(javax.swing.LayoutStyle.ComponentPlacement.UNRELATED)
                .addComponent(lblEstado)
                .addContainerGap(20, Short.MAX_VALUE))
        );

        pack();
        setLocationRelativeTo(null);
    }// </editor-fold>//GEN-END:initComponents

    private void btnIngresarActionPerformed(java.awt.event.ActionEvent evt) {//GEN-FIRST:event_btnIngresarActionPerformed
        final String usr = txtUsuario.getText().trim();
        final String pwd = new String(txtClave.getPassword()).trim();
        final int ventanilla = cmbVentanilla.getSelectedIndex() + 1;

        if (usr.isEmpty() || pwd.isEmpty()) {
            JOptionPane.showMessageDialog(this, "Debe ingresar el usuario y la contrase\u00f1a.", "Datos incompletos", JOptionPane.WARNING_MESSAGE);
            return;
        }

        btnIngresar.setEnabled(false);
        lblEstado.setText("Autenticando con el servidor central...");

        SwingWorker<UsuarioSesion, Void> worker = new SwingWorker<>() {
            @Override
            protected UsuarioSesion doInBackground() {
                controlador.setVentanillaActiva(ventanilla);
                return controlador.iniciarSesion(usr, pwd);
            }

            @Override
            protected void done() {
                try {
                    UsuarioSesion sesion = get();
                    if (sesion != null && sesion.isAutenticado()) {
                        lblEstado.setText("Acceso concedido. Abriendo estaci\u00f3n...");
                        DashboardView dash = new DashboardView(controlador);
                        dash.setVisible(true);
                        dispose();
                    } else {
                        btnIngresar.setEnabled(true);
                        String msg = sesion != null ? sesion.getMensaje() : "Error de credenciales.";
                        lblEstado.setText("Fallo de acceso: " + msg);
                        JOptionPane.showMessageDialog(LoginView.this, msg, "Acceso Denegado", JOptionPane.ERROR_MESSAGE);
                    }
                } catch (Exception ex) {
                    btnIngresar.setEnabled(true);
                    lblEstado.setText("Error al conectar: " + ex.getMessage());
                    JOptionPane.showMessageDialog(LoginView.this, "Error de conexi\u00f3n con el servicio: " + ex.getMessage(), "Error de Red", JOptionPane.ERROR_MESSAGE);
                }
            }
        };
        worker.execute();
    }//GEN-LAST:event_btnIngresarActionPerformed

    /**
     * @param args the command line arguments
     */
    public static void main(String args[]) {
        try {
            for (javax.swing.UIManager.LookAndFeelInfo info : javax.swing.UIManager.getInstalledLookAndFeels()) {
                if ("Nimbus".equals(info.getName()) || "Windows".equals(info.getName())) {
                    javax.swing.UIManager.setLookAndFeel(info.getClassName());
                    break;
                }
            }
        } catch (Exception ignored) {
        }

        java.awt.EventQueue.invokeLater(() -> {
            new LoginView().setVisible(true);
        });
    }

    // Variables declaration - do not modify//GEN-BEGIN:variables
    private javax.swing.JButton btnIngresar;
    private javax.swing.JComboBox<String> cmbVentanilla;
    private javax.swing.JLabel jLabelClave;
    private javax.swing.JLabel jLabelUsuario;
    private javax.swing.JLabel jLabelVentanilla;
    private javax.swing.JLabel lblEstado;
    private javax.swing.JLabel lblLogo;
    private javax.swing.JLabel lblSubtitulo;
    private javax.swing.JLabel lblTitulo;
    private javax.swing.JPasswordField txtClave;
    private javax.swing.JTextField txtUsuario;
    // End of variables declaration//GEN-END:variables
}