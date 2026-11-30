import { redirect } from "next/navigation";
import { serverConfig } from "@/shared/config/server";

export default function AdminHome() {
  redirect(serverConfig.singleHost ? "/admin/restaurants" : "/restaurants");
}
