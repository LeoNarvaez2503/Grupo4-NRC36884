package ec.edu.monster.cliesc.mashup;

import java.awt.BasicStroke;
import java.awt.BorderLayout;
import java.awt.Color;
import java.awt.Cursor;
import java.awt.Desktop;
import java.awt.Dimension;
import java.awt.FlowLayout;
import java.awt.Font;
import java.awt.FontMetrics;
import java.awt.Graphics;
import java.awt.Graphics2D;
import java.awt.GridLayout;
import java.awt.Point;
import java.awt.RenderingHints;
import java.awt.event.MouseAdapter;
import java.awt.event.MouseEvent;
import java.awt.event.MouseMotionAdapter;
import java.awt.geom.Path2D;
import java.awt.image.BufferedImage;
import java.net.URI;
import java.net.URL;
import java.net.URLConnection;
import java.util.ArrayList;
import java.util.List;
import java.util.Locale;
import java.util.Set;
import java.util.concurrent.ConcurrentHashMap;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import javax.imageio.ImageIO;
import javax.swing.BorderFactory;
import javax.swing.DefaultListModel;
import javax.swing.JButton;
import javax.swing.JComboBox;
import javax.swing.JLabel;
import javax.swing.JList;
import javax.swing.JOptionPane;
import javax.swing.JPanel;
import javax.swing.JScrollPane;
import javax.swing.JTextArea;
import javax.swing.JTextField;
import javax.swing.SwingUtilities;
import javax.swing.SwingWorker;

/**
 * Panel Swing moderno para el Localizador de Agencias y Mejor Ruta con mapa real
 * CartoDB Voyager / OpenStreetMap (proyección Web Mercator + OSRM).
 */
public class AgenciasMapaPanel extends JPanel {

    private static final Color BG_PAGE = new Color(248, 250, 252);
    private static final Color BORDER_CARD = new Color(226, 232, 240);
    private static final Color PRIMARY = new Color(37, 99, 235);
    private static final Color SUCCESS = new Color(5, 150, 105);
    private static final Color DANGER = new Color(225, 29, 72);
    private static final Color SLATE = new Color(51, 65, 85);

    private final JComboBox<MashupService.Agencia> cmbAgencia = new JComboBox<>();
    private final JComboBox<String> cmbCriterio = new JComboBox<>(new String[]{
            "Más rápida (menor tiempo)", "Más corta (menor distancia)", "Equilibrada (tiempo + distancia)"});
    private final JTextField txtLatOrigen = new JTextField("-0.31450", 9);
    private final JTextField txtLngOrigen = new JTextField("-78.44260", 9);
    private final JTextArea txtDetalleAgencia = new JTextArea(4, 24);
    private final DefaultListModel<MashupService.RutaOSRM> modeloRutas = new DefaultListModel<>();
    private final JList<MashupService.RutaOSRM> listaRutas = new JList<>(modeloRutas);
    private final DefaultListModel<String> modeloPasos = new DefaultListModel<>();
    private final JList<String> listaPasos = new JList<>(modeloPasos);
    private final MapaTileCanvas mapaCanvas = new MapaTileCanvas();

    private List<MashupService.RutaOSRM> rutasActuales = new ArrayList<>();
    private int rutaSeleccionadaIdx = -1;

    public AgenciasMapaPanel() {
        setLayout(new BorderLayout(14, 14));
        setBorder(BorderFactory.createEmptyBorder(16, 16, 16, 16));
        setBackground(BG_PAGE);

        for (MashupService.Agencia a : MashupService.agenciasActivas()) {
            cmbAgencia.addItem(a);
        }

        // Panel izquierdo de controles
        JPanel izq = new JPanel(new BorderLayout(10, 10));
        izq.setPreferredSize(new Dimension(360, 0));
        izq.setBackground(Color.WHITE);
        izq.setBorder(BorderFactory.createCompoundBorder(
                BorderFactory.createLineBorder(BORDER_CARD, 1, true),
                BorderFactory.createEmptyBorder(14, 14, 14, 14)));

        JPanel controles = new JPanel(new GridLayout(0, 1, 4, 4));
        controles.setBackground(Color.WHITE);

        JPanel presets = new JPanel(new GridLayout(1, 3, 6, 6));
        presets.setBackground(Color.WHITE);
        JButton btnEspe = crearBoton("ESPE", SLATE);
        JButton btnCarolina = crearBoton("La Carolina", SLATE);
        JButton btnCentro = crearBoton("Centro", SLATE);
        presets.add(btnEspe);
        presets.add(btnCarolina);
        presets.add(btnCentro);

        JPanel coords = new JPanel(new GridLayout(1, 4, 4, 4));
        coords.setBackground(Color.WHITE);
        coords.add(new JLabel("Lat:"));
        coords.add(txtLatOrigen);
        coords.add(new JLabel("Lng:"));
        coords.add(txtLngOrigen);

        JButton btnCalcular = crearBoton("Calcular Rutas (OSRM)", SUCCESS);
        JButton btnAbrirOSM = crearBoton("Abrir Ruta en Navegador OSM", PRIMARY);

        controles.add(crearLabel("Origen rápido (o clic en el mapa):"));
        controles.add(presets);
        controles.add(coords);
        controles.add(crearLabel("Agencia EurekaBank Destino:"));
        controles.add(cmbAgencia);
        controles.add(crearLabel("Criterio de Mejor Ruta:"));
        controles.add(cmbCriterio);
        controles.add(btnCalcular);
        controles.add(btnAbrirOSM);

        txtDetalleAgencia.setEditable(false);
        txtDetalleAgencia.setFocusable(false);
        txtDetalleAgencia.setLineWrap(true);
        txtDetalleAgencia.setWrapStyleWord(true);
        txtDetalleAgencia.setBackground(BG_PAGE);
        txtDetalleAgencia.setFont(new Font("SansSerif", Font.PLAIN, 12));
        txtDetalleAgencia.setBorder(BorderFactory.createEmptyBorder(4, 6, 4, 6));

        JScrollPane scDetalle = new JScrollPane(txtDetalleAgencia);
        scDetalle.setPreferredSize(new Dimension(0, 102));
        scDetalle.setBorder(BorderFactory.createTitledBorder("Detalle de Agencia"));

        JPanel topIzq = new JPanel(new BorderLayout(0, 8));
        topIzq.setBackground(Color.WHITE);
        topIzq.add(controles, BorderLayout.NORTH);
        topIzq.add(scDetalle, BorderLayout.CENTER);

        JPanel listas = new JPanel(new GridLayout(2, 1, 8, 8));
        listas.setBackground(Color.WHITE);
        JScrollPane scRutas = new JScrollPane(listaRutas);
        scRutas.setBorder(BorderFactory.createTitledBorder("Rutas Alternativas OSRM"));
        JScrollPane scPasos = new JScrollPane(listaPasos);
        scPasos.setBorder(BorderFactory.createTitledBorder("Instrucciones Paso a Paso"));
        listas.add(scRutas);
        listas.add(scPasos);

        izq.add(topIzq, BorderLayout.NORTH);
        izq.add(listas, BorderLayout.CENTER);

        // Panel derecho: Barra de zoom + Mapa real OSM/CartoDB
        JPanel der = new JPanel(new BorderLayout(8, 8));
        der.setBackground(Color.WHITE);
        der.setBorder(BorderFactory.createCompoundBorder(
                BorderFactory.createLineBorder(BORDER_CARD, 1, true),
                BorderFactory.createEmptyBorder(10, 12, 12, 12)));

        JPanel mapHeader = new JPanel(new BorderLayout());
        mapHeader.setBackground(Color.WHITE);
        JLabel lblMap = new JLabel("Mapa Interactivo Quito / Valle (Arrastrar: mover · Rueda: zoom · Clic: fijar origen)");
        lblMap.setFont(new Font("SansSerif", Font.BOLD, 13));
        lblMap.setForeground(new Color(15, 23, 42));

        JPanel mapTools = new JPanel(new FlowLayout(FlowLayout.RIGHT, 6, 0));
        mapTools.setBackground(Color.WHITE);
        JButton btnZoomIn = crearBoton("+", SLATE);
        JButton btnZoomOut = crearBoton("-", SLATE);
        JButton btnCentrar = crearBoton("Centrar Quito", PRIMARY);
        mapTools.add(btnZoomIn);
        mapTools.add(btnZoomOut);
        mapTools.add(btnCentrar);

        mapHeader.add(lblMap, BorderLayout.WEST);
        mapHeader.add(mapTools, BorderLayout.EAST);

        der.add(mapHeader, BorderLayout.NORTH);
        der.add(mapaCanvas, BorderLayout.CENTER);

        add(izq, BorderLayout.WEST);
        add(der, BorderLayout.CENTER);

        btnEspe.addActionListener(e -> setOrigen(-0.31450, -78.44260, true));
        btnCarolina.addActionListener(e -> setOrigen(-0.18065, -78.48460, true));
        btnCentro.addActionListener(e -> setOrigen(-0.22016, -78.51233, true));
        cmbAgencia.addActionListener(e -> actualizarDetalleAgencia());
        cmbCriterio.addActionListener(e -> aplicarCriterio());
        btnCalcular.addActionListener(e -> calcularRutas());
        btnAbrirOSM.addActionListener(e -> abrirEnOSM());
        btnZoomIn.addActionListener(e -> mapaCanvas.zoomBy(1));
        btnZoomOut.addActionListener(e -> mapaCanvas.zoomBy(-1));
        btnCentrar.addActionListener(e -> mapaCanvas.centrar(-0.235, -78.485, 12));
        listaRutas.addListSelectionListener(e -> {
            if (!e.getValueIsAdjusting() && listaRutas.getSelectedIndex() >= 0) {
                seleccionarRuta(listaRutas.getSelectedIndex());
            }
        });

        actualizarDetalleAgencia();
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

    private void setOrigen(double lat, double lng, boolean centrar) {
        txtLatOrigen.setText(String.format(Locale.US, "%.5f", lat));
        txtLngOrigen.setText(String.format(Locale.US, "%.5f", lng));
        if (centrar) {
            mapaCanvas.centrar(lat, lng, Math.max(mapaCanvas.zoom, 13));
        } else {
            mapaCanvas.repaint();
        }
    }

    private void actualizarDetalleAgencia() {
        MashupService.Agencia a = (MashupService.Agencia) cmbAgencia.getSelectedItem();
        if (a == null) return;
        txtDetalleAgencia.setText(a.nombre + " (" + a.codigo + ")\n" +
                a.direccion + ", " + a.ciudad + "\n" +
                "Tel: " + a.telefono + " | Horario: " + a.horario + "\n" +
                "Servicios: " + a.servicios);
        mapaCanvas.repaint();
    }

    private void calcularRutas() {
        double lat1, lng1;
        try {
            lat1 = Double.parseDouble(txtLatOrigen.getText().trim().replace(",", "."));
            lng1 = Double.parseDouble(txtLngOrigen.getText().trim().replace(",", "."));
        } catch (Exception ex) {
            JOptionPane.showMessageDialog(this, "Coordenadas de origen inválidas.", "Error", JOptionPane.WARNING_MESSAGE);
            return;
        }
        MashupService.Agencia ag = (MashupService.Agencia) cmbAgencia.getSelectedItem();
        if (ag == null) return;

        modeloRutas.clear();
        modeloPasos.clear();
        modeloPasos.addElement("Consultando OSRM...");

        new SwingWorker<List<MashupService.RutaOSRM>, Void>() {
            @Override
            protected List<MashupService.RutaOSRM> doInBackground() throws Exception {
                return MashupService.calcularRutasOSRM(lat1, lng1, ag.lat, ag.lng);
            }

            @Override
            protected void done() {
                try {
                    rutasActuales = get();
                    modeloRutas.clear();
                    for (MashupService.RutaOSRM r : rutasActuales) {
                        modeloRutas.addElement(r);
                    }
                    aplicarCriterio();
                    if (rutaSeleccionadaIdx >= 0 && rutaSeleccionadaIdx < rutasActuales.size()) {
                        mapaCanvas.fitBounds(rutasActuales.get(rutaSeleccionadaIdx).puntos);
                    }
                } catch (Exception ex) {
                    modeloPasos.clear();
                    JOptionPane.showMessageDialog(AgenciasMapaPanel.this, "Error OSRM: " + ex.getMessage(), "Error", JOptionPane.ERROR_MESSAGE);
                }
            }
        }.execute();
    }

    private void aplicarCriterio() {
        if (rutasActuales.isEmpty()) return;
        int idx = cmbCriterio.getSelectedIndex();
        int mejor = 0;
        if (idx == 2) {
            double maxD = rutasActuales.stream().mapToDouble(r -> r.distanciaMetros).max().orElse(1);
            double maxT = rutasActuales.stream().mapToDouble(r -> r.duracionSegundos).max().orElse(1);
            double best = Double.POSITIVE_INFINITY;
            for (int i = 0; i < rutasActuales.size(); i++) {
                double sc = (rutasActuales.get(i).distanciaMetros / maxD) * 0.5
                        + (rutasActuales.get(i).duracionSegundos / maxT) * 0.5;
                if (sc < best) { best = sc; mejor = i; }
            }
        } else {
            for (int i = 1; i < rutasActuales.size(); i++) {
                double cur = idx == 0 ? rutasActuales.get(i).duracionSegundos : rutasActuales.get(i).distanciaMetros;
                double bst = idx == 0 ? rutasActuales.get(mejor).duracionSegundos : rutasActuales.get(mejor).distanciaMetros;
                if (cur < bst) mejor = i;
            }
        }
        listaRutas.setSelectedIndex(mejor);
        seleccionarRuta(mejor);
    }

    private void seleccionarRuta(int idx) {
        this.rutaSeleccionadaIdx = idx;
        modeloPasos.clear();
        if (idx >= 0 && idx < rutasActuales.size()) {
            for (String paso : rutasActuales.get(idx).instrucciones) {
                modeloPasos.addElement(paso);
            }
        }
        mapaCanvas.repaint();
    }

    private void abrirEnOSM() {
        try {
            MashupService.Agencia ag = (MashupService.Agencia) cmbAgencia.getSelectedItem();
            if (ag == null) return;
            String lat1 = txtLatOrigen.getText().trim();
            String lng1 = txtLngOrigen.getText().trim();
            String url = String.format(Locale.US,
                    "https://www.openstreetmap.org/directions?engine=fossgis_osrm_car&route=%s%%2C%s%%3B%.6f%%2C%.6f",
                    lat1, lng1, ag.lat, ag.lng);
            Desktop.getDesktop().browse(URI.create(url));
        } catch (Exception ex) {
            JOptionPane.showMessageDialog(this, "No se pudo abrir el navegador: " + ex.getMessage());
        }
    }

    /**
     * Canvas Web Mercator con tiles reales de CartoDB Voyager / OpenStreetMap.
     */
    private class MapaTileCanvas extends JPanel {

        private static final int TILE_SIZE = 256;
        private static final int MIN_ZOOM = 10;
        private static final int MAX_ZOOM = 17;

        private int zoom = 12;
        private double centerLat = -0.235;
        private double centerLng = -78.485;
        private Point dragStart;
        private boolean dragged;

        private final ConcurrentHashMap<String, BufferedImage> tileCache = new ConcurrentHashMap<>();
        private final Set<String> enDescarga = ConcurrentHashMap.newKeySet();
        private final ExecutorService tilePool = Executors.newFixedThreadPool(4);

        MapaTileCanvas() {
            setBackground(new Color(229, 233, 238));
            setCursor(Cursor.getPredefinedCursor(Cursor.CROSSHAIR_CURSOR));

            addMouseListener(new MouseAdapter() {
                @Override
                public void mousePressed(MouseEvent e) {
                    dragStart = e.getPoint();
                    dragged = false;
                }

                @Override
                public void mouseReleased(MouseEvent e) {
                    if (!dragged && getWidth() > 0 && getHeight() > 0) {
                        double[] latLng = pixelToLatLng(e.getX(), e.getY());
                        setOrigen(latLng[0], latLng[1], false);
                    }
                    dragStart = null;
                }
            });

            addMouseMotionListener(new MouseMotionAdapter() {
                @Override
                public void mouseDragged(MouseEvent e) {
                    if (dragStart == null) return;
                    int dx = e.getX() - dragStart.x;
                    int dy = e.getY() - dragStart.y;
                    if (Math.abs(dx) > 2 || Math.abs(dy) > 2) {
                        dragged = true;
                    }
                    double cx = lngToWorldX(centerLng, zoom) - dx;
                    double cy = latToWorldY(centerLat, zoom) - dy;
                    centerLng = worldXToLng(cx, zoom);
                    centerLat = worldYToLat(cy, zoom);
                    dragStart = e.getPoint();
                    repaint();
                }
            });

            addMouseWheelListener(e -> {
                int delta = e.getWheelRotation() < 0 ? 1 : -1;
                zoomBy(delta);
            });
        }

        void centrar(double lat, double lng, int newZoom) {
            this.centerLat = lat;
            this.centerLng = lng;
            this.zoom = Math.max(MIN_ZOOM, Math.min(MAX_ZOOM, newZoom));
            repaint();
        }

        void zoomBy(int delta) {
            int nuevo = Math.max(MIN_ZOOM, Math.min(MAX_ZOOM, zoom + delta));
            if (nuevo != zoom) {
                zoom = nuevo;
                repaint();
            }
        }

        void fitBounds(List<double[]> pts) {
            if (pts == null || pts.isEmpty() || getWidth() <= 0 || getHeight() <= 0) return;
            double minLat = 90, maxLat = -90, minLng = 180, maxLng = -180;
            for (double[] p : pts) {
                minLat = Math.min(minLat, p[0]);
                maxLat = Math.max(maxLat, p[0]);
                minLng = Math.min(minLng, p[1]);
                maxLng = Math.max(maxLng, p[1]);
            }
            centerLat = (minLat + maxLat) / 2.0;
            centerLng = (minLng + maxLng) / 2.0;
            for (int z = 15; z >= MIN_ZOOM; z--) {
                double dx = Math.abs(lngToWorldX(maxLng, z) - lngToWorldX(minLng, z));
                double dy = Math.abs(latToWorldY(minLat, z) - latToWorldY(maxLat, z));
                if (dx <= getWidth() * 0.78 && dy <= getHeight() * 0.78) {
                    zoom = z;
                    break;
                }
            }
            repaint();
        }

        @Override
        protected void paintComponent(Graphics g) {
            super.paintComponent(g);
            Graphics2D g2 = (Graphics2D) g;
            g2.setRenderingHint(RenderingHints.KEY_ANTIALIASING, RenderingHints.VALUE_ANTIALIAS_ON);

            int w = getWidth();
            int h = getHeight();
            double worldCenterX = lngToWorldX(centerLng, zoom);
            double worldCenterY = latToWorldY(centerLat, zoom);
            double topLeftX = worldCenterX - w / 2.0;
            double topLeftY = worldCenterY - h / 2.0;

            int maxTile = (1 << zoom);
            int startTileX = (int) Math.floor(topLeftX / TILE_SIZE);
            int endTileX = (int) Math.floor((topLeftX + w) / TILE_SIZE);
            int startTileY = (int) Math.floor(topLeftY / TILE_SIZE);
            int endTileY = (int) Math.floor((topLeftY + h) / TILE_SIZE);

            for (int tx = startTileX; tx <= endTileX; tx++) {
                for (int ty = startTileY; ty <= endTileY; ty++) {
                    if (ty < 0 || ty >= maxTile) continue;
                    int wrappedX = ((tx % maxTile) + maxTile) % maxTile;
                    int drawX = (int) Math.round(tx * TILE_SIZE - topLeftX);
                    int drawY = (int) Math.round(ty * TILE_SIZE - topLeftY);

                    BufferedImage tile = obtenerTile(zoom, wrappedX, ty);
                    if (tile != null) {
                        g2.drawImage(tile, drawX, drawY, TILE_SIZE, TILE_SIZE, null);
                    } else {
                        g2.setColor(new Color(238, 242, 246));
                        g2.fillRect(drawX, drawY, TILE_SIZE, TILE_SIZE);
                        g2.setColor(new Color(226, 232, 240));
                        g2.drawRect(drawX, drawY, TILE_SIZE, TILE_SIZE);
                    }
                }
            }

            // Rutas alternativas
            for (int i = 0; i < rutasActuales.size(); i++) {
                if (i == rutaSeleccionadaIdx) continue;
                dibujarRuta(g2, rutasActuales.get(i).puntos, topLeftX, topLeftY,
                        new Color(100, 116, 139, 180), new BasicStroke(3f, BasicStroke.CAP_ROUND, BasicStroke.JOIN_ROUND, 1f, new float[]{8f, 6f}, 0f));
            }
            // Ruta seleccionada con halo blanco
            if (rutaSeleccionadaIdx >= 0 && rutaSeleccionadaIdx < rutasActuales.size()) {
                List<double[]> pts = rutasActuales.get(rutaSeleccionadaIdx).puntos;
                dibujarRuta(g2, pts, topLeftX, topLeftY, new Color(255, 255, 255, 220),
                        new BasicStroke(7.5f, BasicStroke.CAP_ROUND, BasicStroke.JOIN_ROUND));
                dibujarRuta(g2, pts, topLeftX, topLeftY, PRIMARY,
                        new BasicStroke(4.5f, BasicStroke.CAP_ROUND, BasicStroke.JOIN_ROUND));
            }

            // Marcadores de agencias
            MashupService.Agencia selAg = (MashupService.Agencia) cmbAgencia.getSelectedItem();
            for (MashupService.Agencia a : MashupService.agenciasActivas()) {
                int x = (int) Math.round(lngToWorldX(a.lng, zoom) - topLeftX);
                int y = (int) Math.round(latToWorldY(a.lat, zoom) - topLeftY);
                boolean esSel = selAg != null && selAg.codigo.equals(a.codigo);
                dibujarPin(g2, x, y, esSel ? DANGER : SUCCESS, a.codigo);
            }

            // Marcador de origen
            try {
                double latOrig = Double.parseDouble(txtLatOrigen.getText().trim().replace(",", "."));
                double lngOrig = Double.parseDouble(txtLngOrigen.getText().trim().replace(",", "."));
                int ox = (int) Math.round(lngToWorldX(lngOrig, zoom) - topLeftX);
                int oy = (int) Math.round(latToWorldY(latOrig, zoom) - topLeftY);
                dibujarPin(g2, ox, oy, PRIMARY, "ORIGEN");
            } catch (Exception ignored) {
            }

            // Atribución discreta
            String attr = "© OpenStreetMap contributors";
            g2.setFont(new Font("SansSerif", Font.PLAIN, 11));
            FontMetrics fm = g2.getFontMetrics();
            int aw = fm.stringWidth(attr) + 12;
            g2.setColor(new Color(255, 255, 255, 210));
            g2.fillRoundRect(w - aw - 8, h - 24, aw, 18, 6, 6);
            g2.setColor(SLATE);
            g2.drawString(attr, w - aw - 2, h - 11);
        }

        private void dibujarRuta(Graphics2D g2, List<double[]> pts, double topLeftX, double topLeftY,
                Color color, BasicStroke stroke) {
            if (pts == null || pts.size() < 2) return;
            Path2D path = new Path2D.Double();
            for (int i = 0; i < pts.size(); i++) {
                double px = lngToWorldX(pts.get(i)[1], zoom) - topLeftX;
                double py = latToWorldY(pts.get(i)[0], zoom) - topLeftY;
                if (i == 0) path.moveTo(px, py);
                else path.lineTo(px, py);
            }
            g2.setColor(color);
            g2.setStroke(stroke);
            g2.draw(path);
        }

        private void dibujarPin(Graphics2D g2, int x, int y, Color color, String label) {
            g2.setColor(new Color(15, 23, 42, 60));
            g2.fillOval(x - 8, y - 6, 18, 18);
            g2.setColor(Color.WHITE);
            g2.fillOval(x - 9, y - 9, 18, 18);
            g2.setColor(color);
            g2.fillOval(x - 6, y - 6, 12, 12);

            g2.setFont(new Font("SansSerif", Font.BOLD, 11));
            FontMetrics fm = g2.getFontMetrics();
            int tw = fm.stringWidth(label) + 10;
            int lx = x + 10;
            int ly = y - 9;
            g2.setColor(new Color(255, 255, 255, 235));
            g2.fillRoundRect(lx, ly, tw, 18, 8, 8);
            g2.setColor(BORDER_CARD);
            g2.setStroke(new BasicStroke(1f));
            g2.drawRoundRect(lx, ly, tw, 18, 8, 8);
            g2.setColor(new Color(15, 23, 42));
            g2.drawString(label, lx + 5, ly + 13);
        }

        private BufferedImage obtenerTile(int z, int x, int y) {
            String key = z + "/" + x + "/" + y;
            BufferedImage cached = tileCache.get(key);
            if (cached != null) return cached;
            if (enDescarga.add(key)) {
                tilePool.submit(() -> {
                    try {
                        BufferedImage img = descargarTile("https://tile.openstreetmap.org/" + key + ".png");
                        if (img != null) {
                            tileCache.put(key, img);
                            SwingUtilities.invokeLater(this::repaint);
                        }
                    } finally {
                        enDescarga.remove(key);
                    }
                });
            }
            return null;
        }

        private BufferedImage descargarTile(String urlStr) {
            try {
                URLConnection conn = new URL(urlStr).openConnection();
                conn.setRequestProperty("User-Agent", "EurekaBankGR04/1.0 (+https://monster.edu.ec)");
                conn.setConnectTimeout(5000);
                conn.setReadTimeout(7000);
                try (var in = conn.getInputStream()) {
                    return ImageIO.read(in);
                }
            } catch (Exception e) {
                return null;
            }
        }

        private double[] pixelToLatLng(int px, int py) {
            double worldCenterX = lngToWorldX(centerLng, zoom);
            double worldCenterY = latToWorldY(centerLat, zoom);
            double wx = worldCenterX - getWidth() / 2.0 + px;
            double wy = worldCenterY - getHeight() / 2.0 + py;
            return new double[]{worldYToLat(wy, zoom), worldXToLng(wx, zoom)};
        }

        private double lngToWorldX(double lng, int z) {
            return ((lng + 180.0) / 360.0) * TILE_SIZE * (1 << z);
        }

        private double latToWorldY(double lat, int z) {
            double sinLat = Math.sin(Math.toRadians(lat));
            double y = 0.5 - Math.log((1 + sinLat) / (1 - sinLat)) / (4 * Math.PI);
            return y * TILE_SIZE * (1 << z);
        }

        private double worldXToLng(double wx, int z) {
            return (wx / (TILE_SIZE * (1 << z))) * 360.0 - 180.0;
        }

        private double worldYToLat(double wy, int z) {
            double n = Math.PI - (2.0 * Math.PI * wy) / (TILE_SIZE * (1 << z));
            return Math.toDegrees(Math.atan(Math.sinh(n)));
        }
    }
}
