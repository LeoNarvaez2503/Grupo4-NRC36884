package ec.edu.monster.cliesc;

import com.formdev.flatlaf.FlatLightLaf;
import ec.edu.monster.cliesc.controller.AppControlador;
import ec.edu.monster.cliesc.view.LoginView;
import java.awt.Color;
import java.awt.Font;
import java.awt.Insets;
import javax.swing.SwingUtilities;
import javax.swing.UIManager;

/**
 * Punto de entrada del Cliente Escritorio Swing de EurekaBank (Grupo 04).
 * Dominio: ec.edu.monster | Arquitectura MVC Tradicional.
 */
public class WSEurekaBankDesktopClient {

    public static void main(String[] args) {
        System.setProperty("java.net.preferIPv4Stack", "true");
        try {
            FlatLightLaf.setup();
            UIManager.put("Component.arc", 10);
            UIManager.put("Button.arc", 10);
            UIManager.put("TextComponent.arc", 8);
            UIManager.put("Component.focusWidth", 1);
            UIManager.put("TabbedPane.selectedBackground", Color.WHITE);
            UIManager.put("TabbedPane.underlineColor", new Color(37, 99, 235));
            UIManager.put("TabbedPane.tabHeight", 38);
            UIManager.put("TabbedPane.tabInsets", new Insets(6, 16, 6, 16));
            UIManager.put("Table.rowHeight", 30);
            UIManager.put("Table.showHorizontalLines", true);
            UIManager.put("Table.intercellSpacing", new java.awt.Dimension(0, 1));
            UIManager.put("defaultFont", new Font("SansSerif", Font.PLAIN, 13));
        } catch (Exception ignored) {
        }
        SwingUtilities.invokeLater(() -> {
            AppControlador controlador = new AppControlador();
            LoginView vista = new LoginView(controlador);
            vista.setVisible(true);
        });
    }
}
