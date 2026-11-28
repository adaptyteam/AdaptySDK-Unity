package com.adapty.demo;

import android.content.Context;
import android.graphics.Color;
import android.graphics.Typeface;
import android.view.View;
import android.widget.LinearLayout;
import android.widget.TextView;
import com.adapty.ui.AdaptyCustomElementContent;
import com.adapty.ui.AdaptyCustomElementContext;
import com.adapty.ui.AdaptyUI;
import java.util.Map;

/** Draws the review_card custom element of a flow with plain Android views. */
public final class DemoCustomElements {

    /** Called once from C# at launch, before any flow is created. */
    public static void register() {
        AdaptyUI.setCustomElementsResolver((type, id) ->
            "review_card".equals(type)
                ? AdaptyCustomElementContent.Companion.view(DemoCustomElements::reviewCard)
                : null
        );
    }

    private static View reviewCard(Context context, AdaptyCustomElementContext element) {
        CharSequence text = element.text("text");
        CharSequence author = element.text("author");
        Map<String, Object> payload = element.getPayloadMap();
        Object rating = payload == null ? null : payload.get("rating");
        int stars = rating instanceof Number ? Math.max(0, Math.min(5, ((Number) rating).intValue())) : 5;

        TextView starsView = new TextView(context);
        starsView.setText("★★★★★".substring(0, stars) + "☆☆☆☆☆".substring(stars));
        starsView.setTextColor(Color.rgb(255, 149, 0));
        starsView.setTextSize(20);

        TextView textView = new TextView(context);
        textView.setText(text != null ? text : "Renewed twice already. Support answered as quickly as promised.");
        textView.setTextSize(16);

        TextView authorView = new TextView(context);
        authorView.setText("— " + (author != null ? author : "Marta S."));
        authorView.setTypeface(Typeface.DEFAULT_BOLD);

        LinearLayout card = new LinearLayout(context);
        card.setOrientation(LinearLayout.VERTICAL);
        card.addView(starsView);
        card.addView(textView);
        card.addView(authorView);
        return card;
    }
}
