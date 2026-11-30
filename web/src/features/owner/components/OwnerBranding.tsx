"use client";

import { useQueryClient } from "@tanstack/react-query";
import { useRouter } from "next/navigation";
import { saveBranding, saveLogo } from "../api/ownerApi";
import { useRestaurant } from "../hooks/useOwner";
import { applyBrandCss, BrandingEditor } from "./BrandingEditor";

export function OwnerBranding() {
  const client = useQueryClient();
  const router = useRouter();
  const restaurant = useRestaurant();
  return (
    <BrandingEditor
      restaurant={restaurant.data}
      save={saveBranding}
      saveLogo={async (content) => {
        const logo = await saveLogo(content);
        router.refresh();
        return logo;
      }}
      onSaved={async (values) => {
        // The owner's own screens wear the new colours at once.
        applyBrandCss(values.primaryColor, values.secondaryColor ?? null);
        await client.invalidateQueries({ queryKey: ["owner", "restaurant"] });
        router.refresh();
      }}
    />
  );
}
